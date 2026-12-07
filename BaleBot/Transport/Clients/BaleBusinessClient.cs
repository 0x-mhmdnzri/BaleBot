namespace Bale.Client;

public sealed class BaleBusinessClient(BaleClient client)
{
    public Task<User> GetMeAsync(CancellationToken cancellationToken) =>
        client.SendTypedAsync<User>("getMe", new {}, null, cancellationToken, business: true);

    public Task<Message> SendMessageAsync(SendMessageRequest request, CancellationToken cancellationToken) =>
        client.SendTypedAsync<Message>("sendMessage", request, null, cancellationToken, business: true);

    public Task<Message> ForwardMessageAsync(ForwardMessageRequest request, CancellationToken cancellationToken) =>
        client.SendTypedAsync<Message>("forwardMessage", request, null, cancellationToken, business: true);

    public Task<Message> SendPhotoAsync(SendPhotoRequest request, CancellationToken cancellationToken) =>
        client.SendTypedAsync<Message>("sendPhoto", request, null, cancellationToken, business: true);

    public Task<Message> SendAudioAsync(SendAudioRequest request, CancellationToken cancellationToken) =>
        client.SendTypedAsync<Message>("sendAudio", request, null, cancellationToken, business: true);

    public Task<Message> SendDocumentAsync(SendDocumentRequest request, CancellationToken cancellationToken) =>
        client.SendTypedAsync<Message>("sendDocument", request, null, cancellationToken, business: true);

    public Task<Message> SendVideoAsync(SendVideoRequest request, CancellationToken cancellationToken) =>
        client.SendTypedAsync<Message>("sendVideo", request, null, cancellationToken, business: true);
}
