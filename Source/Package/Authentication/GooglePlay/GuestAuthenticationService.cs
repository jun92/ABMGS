using Microsoft.Extensions.Logging;
using SyncnetPlatform.Repositories;

namespace SyncnetPlatform.Authentication.GooglePlay
{
    public class GuestAuthenticationService(
        ILogger<GuestAuthenticationService> logger,
        IExternalIdentityRepository externalIdentityRepository,
        IPlayerModelRepository playerModelRepository)
        : IGuestAuthenticationService
    {
        private readonly ILogger<GuestAuthenticationService> _logger = logger;
        private readonly Random _random = new Random();

        public async Task<Guid> Auth(string identifier)
        {
            Guid retVal = await externalIdentityRepository.GetOrCreate(Databases.IdProviderType.Guest, identifier);
            await playerModelRepository.GetOrCreate(retVal, "Guest" + RandomGuestId(6));

            return retVal;
        }

        protected string RandomGuestId(int length)
        {
            return new string(
                Enumerable
                    .Repeat("0123456789", length)
                    .Select(s => s[_random.Next(s.Length)])
                    .ToArray());
        }
    }
}