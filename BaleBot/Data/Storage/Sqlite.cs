using System.Runtime.InteropServices;
using System.Text;

namespace Bale.Core;

internal sealed class Sqlite : IDisposable
{
    private const int Row = 100;
    private const int Done = 101;
    private readonly IntPtr connection;

    static Sqlite()
    {
        NativeLibrary.SetDllImportResolver(typeof(Sqlite).Assembly, (name, assembly, _) =>
        {
            if (name != "bale_sqlite")
                return IntPtr.Zero;
            var library = OperatingSystem.IsWindows() ? "winsqlite3.dll" :
                OperatingSystem.IsMacOS() ? "libsqlite3.dylib" : "libsqlite3.so.0";
            if (!NativeLibrary.TryLoad(library, assembly,
                OperatingSystem.IsWindows() ? DllImportSearchPath.System32 : null, out var address))
                throw new DllNotFoundException("The operating system SQLite library is required.");
            return address;
        });
    }

    internal Sqlite(string path)
    {
        if (path != ":memory:")
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var result = Native.Open(path, out connection, 0x2 | 0x4 | 0x10000, IntPtr.Zero);
        if (result != 0)
        {
            Native.Close(connection);
            throw new IOException("Unable to open the SQLite database.");
        }
        try { Check(Native.BusyTimeout(connection, 5000)); }
        catch { Dispose(); throw; }
    }

    internal int Execute(string sql, params object?[] values)
    {
        using var statement = Prepare(sql, values);
        var result = Native.Step(statement.Handle);
        while (result == Row)
            result = Native.Step(statement.Handle);
        Check(result, Done);
        return Native.Changes(connection);
    }

    internal List<T> Query<T>(string sql, Func<Statement, T> read, params object?[] values)
    {
        using var statement = Prepare(sql, values);
        var rows = new List<T>();
        int result;
        while ((result = Native.Step(statement.Handle)) == Row)
            rows.Add(read(statement));
        Check(result, Done);
        return rows;
    }

    internal T Transaction<T>(Func<T> operation)
    {
        Execute("BEGIN IMMEDIATE");
        try
        {
            var result = operation();
            Execute("COMMIT");
            return result;
        }
        catch
        {
            Execute("ROLLBACK");
            throw;
        }
    }

    private Statement Prepare(string sql, object?[] values)
    {
        var result = Native.Prepare(connection, sql, -1, out var handle, IntPtr.Zero);
        using var cleanup = new Statement(handle);
        Check(result);
        for (var index = 0; index < values.Length; index++)
        {
            result = values[index] switch
            {
                null => Native.BindNull(handle, index + 1),
                long number => Native.BindLong(handle, index + 1, number),
                int number => Native.BindLong(handle, index + 1, number),
                string text => Native.BindText(handle, index + 1, Encoding.UTF8.GetBytes(text + "\0"), Encoding.UTF8.GetByteCount(text), new IntPtr(-1)),
                _ => throw new ArgumentException("Unsupported SQLite parameter.")
            };
            Check(result);
        }
        return cleanup.Release();
    }

    private static void Check(int result, int expected = 0)
    {
        if (result != expected)
            throw new IOException($"SQLite operation failed with code {result}.");
    }

    public void Dispose() => Native.Close(connection);

    internal sealed class Statement(IntPtr handle) : IDisposable
    {
        internal IntPtr Handle { get; private set; } = handle;
        internal long Long(int index) => Native.ColumnLong(Handle, index);
        internal long? NullableLong(int index) => Native.ColumnType(Handle, index) == 5 ? null : Long(index);
        internal string? Text(int index)
        {
            var text = Native.ColumnText(Handle, index);
            return text == IntPtr.Zero ? null : Marshal.PtrToStringUTF8(text, Native.ColumnBytes(Handle, index));
        }

        internal Statement Release()
        {
            var result = new Statement(Handle);
            Handle = IntPtr.Zero;
            return result;
        }

        public void Dispose()
        {
            if (Handle != IntPtr.Zero)
                Native.Finalize(Handle);
        }
    }

    private static class Native
    {
        private const string Library = "bale_sqlite";
        [DllImport(Library, EntryPoint = "sqlite3_open_v2", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int Open([MarshalAs(UnmanagedType.LPUTF8Str)] string path, out IntPtr db, int flags, IntPtr vfs);
        [DllImport(Library, EntryPoint = "sqlite3_close_v2", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int Close(IntPtr db);
        [DllImport(Library, EntryPoint = "sqlite3_busy_timeout", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int BusyTimeout(IntPtr db, int ms);
        [DllImport(Library, EntryPoint = "sqlite3_prepare_v2", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int Prepare(IntPtr db, [MarshalAs(UnmanagedType.LPUTF8Str)] string sql, int bytes, out IntPtr statement, IntPtr tail);
        [DllImport(Library, EntryPoint = "sqlite3_step", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int Step(IntPtr statement);
        [DllImport(Library, EntryPoint = "sqlite3_finalize", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int Finalize(IntPtr statement);
        [DllImport(Library, EntryPoint = "sqlite3_bind_null", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int BindNull(IntPtr statement, int index);
        [DllImport(Library, EntryPoint = "sqlite3_bind_int64", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int BindLong(IntPtr statement, int index, long value);
        [DllImport(Library, EntryPoint = "sqlite3_bind_text", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int BindText(IntPtr statement, int index, byte[] text, int bytes, IntPtr destructor);
        [DllImport(Library, EntryPoint = "sqlite3_column_int64", CallingConvention = CallingConvention.Cdecl)]
        internal static extern long ColumnLong(IntPtr statement, int index);
        [DllImport(Library, EntryPoint = "sqlite3_column_text", CallingConvention = CallingConvention.Cdecl)]
        internal static extern IntPtr ColumnText(IntPtr statement, int index);
        [DllImport(Library, EntryPoint = "sqlite3_column_bytes", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int ColumnBytes(IntPtr statement, int index);
        [DllImport(Library, EntryPoint = "sqlite3_column_type", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int ColumnType(IntPtr statement, int index);
        [DllImport(Library, EntryPoint = "sqlite3_changes", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int Changes(IntPtr db);
    }
}
