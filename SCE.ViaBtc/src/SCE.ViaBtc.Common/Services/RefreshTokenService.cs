using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCE.ViaBtc.Common.Services
{
    public class RefreshTokenService
    {
        private readonly HashSet<string> _antpoolApiKeys = new HashSet<string>();
        public RefreshTokenService()
        {
            InitApiKeys();
        }

        private void InitApiKeys()
        {
            var settings = LocalConfig.Instance.GetSettings();
            foreach (var user in settings.ViaBtcUsers)
            {
                if (user.AntpoolTokenInfo?.RefreshIntervalMinutes > 0)
                    _antpoolApiKeys.Add(user.ApiKey);
            }
        }

        public void ProcessRefresh()
        {
            foreach (var item in _antpoolApiKeys)
            {
                var client = new AntpoolApi();
                client.RefreshToken(item);
            }
        }
    }
}
