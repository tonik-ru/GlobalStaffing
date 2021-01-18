using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WyreApi.Model
{
    public enum ApiEnvironment
    {
        Sandbox,
        Production
    }

    public enum EndpointSecurityType
    {
        None,
        ApiKey,
        Signed,
    }
}
