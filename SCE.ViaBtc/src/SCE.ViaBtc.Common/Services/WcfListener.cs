using System;
using System.ServiceModel;
using System.ServiceModel.Description;
using SCE.ViaBtc.Common.Interfaces;

namespace SCE.ViaBtc.Common.Services
{
    public class WcfListener
    {
        private ServiceHost _serviceHost;

        public void StartListener(string url)
        {
            _serviceHost = new ServiceHost(typeof(ViaBtcApi), new Uri(url));
            _serviceHost.AddServiceEndpoint(typeof(IViaBtcContractService), new BasicHttpBinding(), "");
            ServiceMetadataBehavior soapBehavior = new ServiceMetadataBehavior { HttpGetEnabled = true,  };
            UseRequestHeadersForMetadataAddressBehavior headerBehavior = new UseRequestHeadersForMetadataAddressBehavior();
            _serviceHost.Description.Behaviors.Add(soapBehavior);
            _serviceHost.Description.Behaviors.Add(headerBehavior);

            WebHttpBehavior restBehavior = new WebHttpBehavior { AutomaticFormatSelectionEnabled = true };
            _serviceHost.AddServiceEndpoint(typeof(IViaBtcContractService), new WebHttpBinding(), "rest").EndpointBehaviors.Add(restBehavior);

            _serviceHost.Open();
        }

        public void StopListener()
        {
            _serviceHost?.Close();
        }
    }
}
