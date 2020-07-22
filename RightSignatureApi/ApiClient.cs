using RestSharp;
using RestSharp.Serializers.NewtonsoftJson;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using RightSignatureApi.Model;

namespace RightSignatureApi
{
    public class ApiClient
    {
        private RestClient client;
        private string apiKey;
        private string apiSecret;

        public ApiClient(string apiSecret)
        {
            string url = "https://api.rightsignature.com";

            client = new RestClient(url);
            //client.UseNewtonsoftJson();
            client.UseSerializer(() => new JsonNetSerializer());
            this.apiSecret = apiSecret;
        }

        public Task<object> Me()
        {
            var req = new RestRequest($"/public/v1/me", Method.GET);
            return ExecuteRequest<object>(req, null);
        }

        public Task<GetReusableTemplatesResponse> GetReusableTemplates()
        {
            var req = new RestRequest($"/public/v1/reusable_templates");
            return ExecuteRequest<GetReusableTemplatesResponse>(req);
        }

        public Task<GetReusableTemplateResponse> GetReusableTemplate(string templateId)
        {
            var req = new RestRequest($"/public/v1/reusable_templates/{templateId}");
            return ExecuteRequest<GetReusableTemplateResponse>(req);
        }

        public async Task<SendDocumentResponse> SendDocument(string templateId, SendDocumentRequest doc)
        {
            var req = new RestRequest($"/public/v1/reusable_templates/{templateId}/send_document", Method.POST);
            var res = await ExecuteRequest<SendDocumentResponse>(req, doc).ConfigureAwait(false);
            return res;
        }

        public async Task<SendDocumentResponse> PrepareDocument(string templateId, SendDocumentRequest doc)
        {
            var req = new RestRequest($"/public/v1/reusable_templates/{templateId}/send_document", Method.POST);
            var res = await ExecuteRequest<SendDocumentResponse>(req, doc).ConfigureAwait(false);
            return res;
        }

        public async Task<GetDocumentResponse> GetDocument(string id)
        {
            var req = new RestRequest($"/public/v1/documents/{id}");
            var res = await ExecuteRequest<GetDocumentResponse>(req).ConfigureAwait(false);
            return res;
        }

        //public async Task<GetDocumentResponse> GetArchivedDocument(string id)
        //{
        //    var req = new RestRequest($"/public/v1/archived_documents_by_original_guid/{id}");
        //    var res = await ExecuteRequest<GetDocumentResponse>(req);
        //    return res;
        //}

        public Task<ListDocumentsResponse> ListDocuments(int page = 0)
        {
            var req = new RestRequest($"/public/v1/documents");
            if (page > 0)
                req.AddQueryParameter("page", $"{page}");
            return ExecuteRequest<ListDocumentsResponse>(req);
        }

        protected async Task<T> ExecuteRequest<T>(IRestRequest req, object body = null) where T : new()
        {
            if (body != null)
                req.AddJsonBody(body);

            req.AddHeader("Authorization", $"Basic {apiSecret}");

            var res = await client.ExecuteAsync<T>(req).ConfigureAwait(false);
            if (res.IsSuccessful)
                return res.Data;

            //var err = client.Deserialize<ErrorResponse>(res);
            //if (err.Data != null)
            //    throw new ApplicationException($"Type: {err.Data.Type}, Message: {err.Data.Message}");
            throw new ApplicationException(res.Content);

            return default(T);
        }
    }
}
