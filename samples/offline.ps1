$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    function Invoke-Bale {
        dotnet run --project src/Hosts/Bale.Console --no-build -- @args
        if ($LASTEXITCODE -ne 0) { throw "Bale exited with code $LASTEXITCODE." }
    }
    Invoke-Bale demo
    Invoke-Bale doctor
    Invoke-Bale bot message send --request-file samples/bot-keyboard.json --dry-run
    Invoke-Bale bot media album --request-file samples/bot-album.json --file photo_part=samples/demo-photo.png --dry-run
    Invoke-Bale bot commands set --request-file samples/bot-commands.json --dry-run
    Invoke-Bale business message send --request-file samples/business-message.json --dry-run
    Invoke-Bale safir otp --request-file samples/safir-otp.json --dry-run
    Invoke-Bale safir secure-template --request-file samples/safir-template.json --dry-run
    Invoke-Bale bot payment invoice --chat 17 --payer 17 --order-id demo-order --request-file samples/payment.json --dry-run
    Invoke-Bale links build --type miniapp --target example_bot --name shop --value demo
} finally {
    Pop-Location
}
