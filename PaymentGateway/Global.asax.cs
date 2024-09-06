using GlobalStaffing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Http;
using System.Web.Routing;

namespace PaymentGateway
{
    public class WebApiApplication : System.Web.HttpApplication
    {
        protected void Application_Start()
        {
            GlobalConfiguration.Configure(WebApiConfig.Register);
            GlobalStaffingCrypto.Services.ServiceFactory.RegisterSingletonService<GlobalStaffingCrypto.Services.IWyreWalletService>(() => GlobalStaffing.Biz.Services.ServiceFactory.GetWyreCustomerWalletService());
            GlobalStaffingCrypto.Services.ServiceFactory.RegisterSingletonService<GlobalStaffingCrypto.Services.IWyreApiKeyService>(() => GlobalStaffing.Biz.Services.ServiceFactory.GetWyreApiKeyService());
            SwaggerConfig.Register();
        }
    }
}
