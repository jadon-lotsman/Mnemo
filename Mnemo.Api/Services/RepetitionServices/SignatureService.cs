using Microsoft.Extensions.Options;
using Mnemo.Services.Options;
using Mnemo.Services.RepetitionService;
using Mnemo.Services.RepetitionServices.TaskObjects;
using System.Security.Cryptography;
using System.Text;

namespace Mnemo.Services.RepetitionServices
{
    public class SignatureService(IOptions<SignatureOptions> _sgnOpt)
    {
        private readonly byte[] _keyBytes = Encoding.UTF8.GetBytes(_sgnOpt.Value.Key);


        public string CreateSignature(int userId, TaskPayload payload)
        {
            var hash = ComputeHash(userId, payload);
            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        public bool IsValidSignature(int userId, TaskPayload payload, string? recievedHex)
        {
            if (string.IsNullOrWhiteSpace(recievedHex))
                return false;


            if (!IsValidTimestamp(payload.Timestamp))
                return false;


            byte[] receivedHash;
            try
            {
                receivedHash = Convert.FromHexString(recievedHex);
            }
            catch (FormatException)
            {
                return false;
            }

            byte[] expectedHash;
            expectedHash = ComputeHash(userId, payload);

            return CryptographicOperations.FixedTimeEquals(expectedHash, receivedHash);
        }

        private byte[] ComputeHash(int userId, TaskPayload payload)
        {
            string str = FormattableString.Invariant($"{userId}:{payload.Nonce}:{payload.EntryId}:{payload.TaskTypeInt}:{payload.Timestamp}");
            byte[] plBytes = Encoding.UTF8.GetBytes(str);

            return HMACSHA256.HashData(_keyBytes, plBytes);
        }

        private bool IsValidTimestamp(long payloadTimestampMs)
        {
            long currentMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            long ageMs = currentMs - payloadTimestampMs;

            return ageMs >= -5000 && ageMs <= _sgnOpt.Value.SignatureTtlMs;
        }
    }
}
