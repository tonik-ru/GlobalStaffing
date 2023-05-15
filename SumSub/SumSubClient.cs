#region using

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using Newtonsoft.Json;
using SumSub.Enums;
using SumSub.Models;

#endregion

namespace SumSub
{
    public class SumSubClient
    {
        // https://developers.sumsub.com/api-reference/

        // The description of the authorization method is available here: https://developers.sumsub.com/api-reference/#app-tokens
        private readonly string _sumsubSecretKey = "SUMSUB_SECRET_KEY"; // Example: Hej2ch71kG2kTd1iIUDZFNsO5C1lh5Gq
        private readonly string _sumsubAppToken = "SUMSUB_APP_TOKEN";  // Example: tst:uY0CgwELmgUAEyl4hNWxLngb.0WSeQeiYny4WEqmAALEAiK2qTC96fBad
        public static readonly string _sumsubTestBaseUrl = "https://test-api.sumsub.com";
        public static readonly string _sumsubProductionBaseUrl = "https://api.sumsub.com"; 
        private readonly string _sumsubBaseUrl;


        public SumSubClient(string appToken, string secretKey, bool sandboxEnv)
        {
            _sumsubAppToken = appToken;
            _sumsubSecretKey = secretKey;
            _sumsubBaseUrl = sandboxEnv ? _sumsubTestBaseUrl : _sumsubProductionBaseUrl;
        }


        #region Sync

        public AccessToken GetAccessToken(string userId, string levelName)
        {
            return GetAccessTokenAsync(userId, levelName).GetAwaiter().GetResult();
        }

        /// <summary>
        /// An applicant is an entity representing one physical person. It may have several ID documents attached, like an ID card or a passport.
        /// Many additional photos of different documents can be attached to the same applicant.
        /// </summary>
        /// <param name="applicantModel" description="An object representing an applicant"></param>
        /// <returns>SumSub Applicant</returns>
        public Applicant CreateApplicant(CreateApplicantModel applicantModel, string levelName)
        {
            return CreateApplicantAsync(applicantModel,levelName).GetAwaiter().GetResult();
        }

        /// <summary>
        /// This method updates required documents list according to the level provided. In case you need to add one more step to the check,
        /// for example, only the id document and the selfie have been requested at first, and after the check has been completed you need
        /// to get the proof of address, so you need to add one more step to the current list of required documents.
        /// </summary>
        /// <param name="applicantId" required="yes" description="Applicant ID"></param>
        /// <param name="levelName" required="yes" description="Name of new user verification steps configuration from the dashboard on test
        /// and production environments."></param>
        /// <returns></returns>
        public Applicant ChangingRequiredDocumentSetLevel(string applicantId, string levelName)
        {
            return ChangingRequiredDocumentSetLevelAsync(applicantId, levelName).GetAwaiter().GetResult();
        }

        /// <summary>
        /// A method gets a multipart form: ID doc JSON metadata and, optionally, a document photo. If the ID doc with this type already exists,
        /// its data will be merged. Existing data will be overwritten if they also present in the new object. However, a new image will be added nonetheless.
        /// If document metadata are not known yet, just send type and a country. E.g. "PASSPORT" and "GBR". These two fields are mandatory.
        /// </summary>
        /// <param name="applicantId"></param>
        /// <param name="metadata" description="An object representing an ID document"></param>
        /// <param name="photoFilePath" description="A photo of a document"></param>
        /// <returns></returns>
        public AddingIdDocumentResp AddingIdDocument(string applicantId, DocumentMetadata metadata, string photoFilePath = "")
        {
            return AddingIdDocumentAsync(applicantId, metadata, photoFilePath).GetAwaiter().GetResult();
        }

        /// <summary>
        /// To get current requiredIdDocs
        /// </summary>
        /// <param name="applicantId"></param>
        /// <returns></returns>
        public RequiredIdDocsResp GetRequiredIdDocs(string applicantId)
        {
            return GetRequiredIdDocsAsync(applicantId).GetAwaiter().GetResult();
        }

        /// <summary>
        /// During the verification we also extract data from the applicant's id docs. To get the full structured
        /// view of an applicant you should perform the following request.
        /// </summary>
        /// <param name="externalUserId" description="Applicant id"></param>
        public Applicant GetApplicantData(string applicantId)
        {
           return GetApplicantDataAsync(applicantId).GetAwaiter().GetResult();
        }

        /// <summary>
        /// You may want to use the second request when you don't know an applicant id yet. E.g. when WebSDK created
        /// an applicant for you and we called your webhook endpoint.
        /// </summary>
        /// <param name="externalUserId" description="User id in your system"></param>
        public Applicant GetApplicantDataByUser(string externalUserId)
        {
           return GetApplicantDataByUserAsync(externalUserId).GetAwaiter().GetResult();
        }

        /// <summary>
        /// If you want to change an applicant's data you can issue a PATCH request instead of creating a new applicant, which is highly discouraged.
        /// This method patches the fields in the info key of the applicant
        /// </summary>
        /// <param name="info" description="Field in the info attribute that should be changed"></param>
        /// <param name="applicantId"></param>
        /// <param name="unsetFields" description="Comma-separated list of fields to unset"></param>
        public Applicant ChangingApplicantData(Info info, string applicantId, string unsetFields = "")
        {
            return ChangingApplicantDataAsync(info, applicantId, unsetFields).GetAwaiter().GetResult();
        }

        /// <summary>
        /// It is recommended that you use this method if you not only need an applicant’s status, but also information about documents.
        /// </summary>
        /// <param name="applicantId"></param>
        /// <returns></returns>
        public RequiredIdDocsStatus GetApplicantStatus(string applicantId)
        {
            return GetApplicantStatusAsync(applicantId).GetAwaiter().GetResult();
        }

        /// <summary>
        /// You can programmatically ask us to re-check an applicant in cases where you or your user believe that our system made a mistake,
        /// or you want to request some additional checks agreed with us in advance. To do so you should explicitly move an applicant to
        /// the pending state by performing the following request.
        /// </summary>
        /// <param name="applicantId"></param>
        /// <param name="reason" description ="Status change reason"></param>
        /// <returns></returns>
        public string RequestingAnApplicantReCheck(string applicantId, string reason = "")
        {
            return RequestingAnApplicantReCheckAsync(applicantId, reason).GetAwaiter().GetResult();
        }

        /// <summary>
        /// You can programmatically request applicant check with flow that somehow differs from your usual checks.
        /// </summary>
        /// <param name="applicantId"></param>
        /// <param name="reasonCode" description="Code of the new flow"></param>
        /// <returns></returns>
        public string RequestingAnApplicantReCheckWithDifferentVerificationType(string applicantId, string reasonCode)
        {
            return RequestingAnApplicantReCheckWithDifferentVerificationTypeAsync(applicantId, reasonCode).GetAwaiter().GetResult();
        }

        /// <summary>
        /// If you are interested in receiving images that were part of the final verification, you should use this method.
        /// </summary>
        /// <param name="inspectionId" description="it's a part of an applicant"></param>
        /// <param name="imageId" description="image IDs that represent a document"></param>
        /// <returns></returns>
        public DocImg  GettingDocumentImages(string inspectionId, string imageId)
        {
            return GettingDocumentImagesAsync(inspectionId, imageId).GetAwaiter().GetResult();
        }

        /// <summary>
        /// If for some reason you need to add an applicant to the blacklist, you can use this endpoint. It is necessary to add
        /// the reason for adding the applicant to the blacklist.
        /// </summary>
        /// <param name="applicantId"></param>
        /// <param name="note" description="Reason or note for the applicant added to the blacklist "></param>
        /// <returns></returns>
        public Applicant AddingAnApplicantToBlacklist(string applicantId, string note)
        {
            return AddingAnApplicantToBlacklistAsync(applicantId, note).GetAwaiter().GetResult();
        }

        /// <summary>
        /// In very rare cases, it is required to change the status of the applicant to init. For example, if a user has contacted support with a
        /// request to re-pass verification. Or if the applicant has been rejected with FINAL reviewRejectType and needs to be allowed to re-upload the documents.
        /// </summary>
        /// <param name="applicantId"></param>
        /// <returns></returns>
        public string ResettingAnApplicant(string applicantId)
        {
            return ResettingAnApplicantAsync(applicantId).GetAwaiter().GetResult();
        }

        /// <summary>
        /// This method patches top-level applicant info like email, externalUserId, sourceKey, type for specified applicantId.
        /// The body must contain only those fields that you intend to change. Null fields will be ignored.
        /// </summary>
        /// <param name="applicantId"></param>
        /// <param name="externalUserId" description="New External ID for an applicant"></param>
        /// <param name="email" description="New email"></param>
        /// <param name="sourceKey" description="New sourceKey"></param>
        /// <param name="type" description="New type (individual/company)"></param>
        /// <param name="lang" description="The language in which the applicant should see result of verification"></param>
        /// <returns></returns>
        public Applicant ChangingTopLevelInfo(string applicantId, string externalUserId = "", string email = "", string sourceKey = "", string type = "", string lang = "", bool delete = false )
        {
            return ChangingTopLevelInfoAsync(applicantId, externalUserId, email, sourceKey, type,lang, delete).GetAwaiter().GetResult();
        }

        /// <summary>
        /// This method is intended for data import. For example, in case if you already got a lot of applicants and want to recheck or maintain data consistency.
        /// </summary>
        /// <param name="applicants"></param>
        /// <returns></returns>
        public List<Applicant> ImportApplicants(List<CreateApplicantModel> applicants)
        {
            return ImportApplicantsAsync(applicants).GetAwaiter().GetResult();
        }

        /// <summary>
        /// This method allows you to set a risk level for your applicant by your own criteria.
        /// </summary>
        /// <param name="applicantId"></param>
        /// <param name="riskLevel"></param>
        /// <returns></returns>
        public RiskLevelResp SetRiskLevelForTheApplicant(string applicantId, RiskLevel riskLevel)
        {
            return SetRiskLevelForTheApplicantAsync(applicantId, riskLevel).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Use that method to assign custom tags to applicant profiles.
        /// </summary>
        /// <param name="applicantId"></param>
        /// <param name="tags" description="Array of custom tags strings"></param>
        /// <returns></returns>
        public string AddingCustomApplicantTags(string applicantId, List<string> tags)
        {
            return AddingCustomApplicantTagsAsync(applicantId, tags).GetAwaiter().GetResult();
        }

        public string ResetApplicant(string applicantId)
        {
            return ResetApplicantAsync(applicantId).GetAwaiter().GetResult();
        }
        

        #endregion

        #region Async

        public Task<AccessToken> GetAccessTokenAsync(string userId, string levelName)
        {
            return Task.Run(async () =>
            {
                var response = await SendPost($"/resources/accessTokens?userId={HttpUtility.UrlEncode(userId)}&levelName={levelName}&ttlInSecs=600",
                    new HttpRequestMessage()).ConfigureAwait(false);

                return JsonConvert.DeserializeObject<AccessToken>(ContentToString(response.Content));
            });
        }

        /// <summary>
        /// An applicant is an entity representing one physical person. It may have several ID documents attached, like an ID card or a passport.
        /// Many additional photos of different documents can be attached to the same applicant.
        /// </summary>
        /// <param name="applicantModel" description="An object representing an applicant"></param>
        /// <returns>SumSub Applicant</returns>
        public Task<Applicant> CreateApplicantAsync(CreateApplicantModel applicantModel, string levelName)
        {
            return Task.Run(async () =>
            {
                var requestBody = new HttpRequestMessage(HttpMethod.Post, _sumsubBaseUrl)
                {
                    Content = new StringContent(
                        JsonConvert.SerializeObject(applicantModel, Formatting.None,
                            new JsonSerializerSettings() { NullValueHandling = NullValueHandling.Ignore }),
                        Encoding.UTF8, "application/json"
                    )
                };

                var response = await SendPost($"/resources/applicants?levelName={levelName}", requestBody).ConfigureAwait(false);
                var applicant = JsonConvert.DeserializeObject<Applicant>(ContentToString(response.Content));
                return applicant;
            });
        }

        /// <summary>
        /// This method updates required documents list according to the level provided. In case you need to add one more step to the check,
        /// for example, only the id document and the selfie have been requested at first, and after the check has been completed you need
        /// to get the proof of address, so you need to add one more step to the current list of required documents.
        /// </summary>
        /// <param name="applicantId" required="yes" description="Applicant ID"></param>
        /// <param name="levelName" required="yes" description="Name of new user verification steps configuration from the dashboard on test
        /// and production environments."></param>
        /// <returns></returns>
        public Task<Applicant> ChangingRequiredDocumentSetLevelAsync(string applicantId, string levelName)
        {
            return Task.Run(async () =>
            {
                var changingRequiredDocumentSetLevelModel = new
                {
                    applicantId,
                    levelName = levelName
                };

                var requestBody = new HttpRequestMessage(HttpMethod.Post, _sumsubBaseUrl)
                {
                    Content = new StringContent(
                        JsonConvert.SerializeObject(changingRequiredDocumentSetLevelModel, Formatting.None,
                            new JsonSerializerSettings() { NullValueHandling = NullValueHandling.Ignore }),
                        Encoding.UTF8, "application/json"
                    )
                };

                var response = await SendPost($"/resources/applicants/{applicantId}/moveToLevel?name={levelName}", requestBody).ConfigureAwait(false);
                var applicant = JsonConvert.DeserializeObject<Applicant>(ContentToString(response.Content));

                return applicant;
            });
        }

        /// <summary>
        /// A method gets a multipart form: ID doc JSON metadata and, optionally, a document photo. If the ID doc with this type already exists,
        /// its data will be merged. Existing data will be overwritten if they also present in the new object. However, a new image will be added nonetheless.
        /// If document metadata are not known yet, just send type and a country. E.g. "PASSPORT" and "GBR". These two fields are mandatory.
        /// </summary>
        /// <param name="applicantId"></param>
        /// <param name="metadata" description="An object representing an ID document"></param>
        /// <param name="photoFilePath" description="A photo of a document"></param>
        /// <returns></returns>
        public Task<AddingIdDocumentResp> AddingIdDocumentAsync(string applicantId, DocumentMetadata metadata, string photoFilePath = "")
        {
            return Task.Run(async () =>
            {
                using (var formContent = new MultipartFormDataContent())
                {
                    formContent.Add(new StringContent(
                        JsonConvert.SerializeObject(metadata, Formatting.None,
                            new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }),
                        Encoding.UTF8, "application/json"), "\"metadata\"");

                    if (!string.IsNullOrEmpty(photoFilePath))
                        if (!File.Exists(photoFilePath))
                            throw new Exception("Photo file not found");
                        else
                            formContent.Add(new StreamContent(new MemoryStream(File.ReadAllBytes(photoFilePath))), "content", photoFilePath);

                    var requestBody = new HttpRequestMessage(HttpMethod.Post, _sumsubBaseUrl)
                    {
                        Content = formContent
                    };

                    var response = await SendPost($"/resources/applicants/{applicantId}/info/idDoc", requestBody).ConfigureAwait(false);
                    var applicant = JsonConvert.DeserializeObject<AddingIdDocumentResp>(ContentToString(response.Content));

                    return applicant;
                }
            });
        }
        /// <summary>
        /// To get current requiredIdDocs
        /// </summary>
        /// <param name="applicantId"></param>
        /// <returns></returns>
        public Task<RequiredIdDocsResp> GetRequiredIdDocsAsync(string applicantId)
        {
            return Task.Run(async () =>
            {
                var response = await SendPost($"/resources/applicants/{applicantId}/requiredIdDocs", new HttpRequestMessage(HttpMethod.Post, _sumsubBaseUrl)).ConfigureAwait(false);
                var applicant = JsonConvert.DeserializeObject<RequiredIdDocsResp>(ContentToString(response.Content));

                return applicant;
            });
        }

        /// <summary>
        /// During the verification we also extract data from the applicant's id docs. To get the full structured
        /// view of an applicant you should perform the following request.
        /// </summary>
        /// <param name="externalUserId"></param>
        /// <returns></returns>
        public Task<Applicant> GetApplicantDataAsync(string applicantId)
        {
            return Task.Run(async () =>
            {
                var response = await SendGet($"/resources/applicants/{applicantId}/one")
                    .ConfigureAwait(false);
                var applicant = JsonConvert.DeserializeObject<Applicant>(ContentToString(response.Content));

                return applicant;
            });
        }

        /// <summary>
        /// You may want to use the second request when you don't know an applicant id yet. E.g. when WebSDK created
        /// an applicant for you and we called your webhook endpoint.
        /// </summary>
        /// <param name="externalUserId" description="User id in your system"></param>
        public Task<Applicant> GetApplicantDataByUserAsync(string externalUserId)
        {
            return Task.Run(async () =>
            {
                var response = await SendGet($"/resources/applicants/-;externalUserId={externalUserId}/one")
                    .ConfigureAwait(false);
                var applicant = JsonConvert.DeserializeObject<Applicant>(ContentToString(response.Content));

                return applicant;
            });
        }

        /// <summary>
        /// If you want to change an applicant's data you can issue a PATCH request instead of creating a new applicant, which is highly discouraged.
        /// This method patches the fields in the info key of the applicant
        /// </summary>
        /// <param name="info" description="Field in the info attribute that should be changed"></param>
        /// <param name="applicantId"></param>
        /// <param name="unsetFields" description="Comma-separated list of fields to unset"></param>
        public Task<Applicant> ChangingApplicantDataAsync(Info info, string applicantId, string unsetFields = "")
        {
            return Task.Run(async () =>
            {
                string url = $"/resources/applicants/{applicantId}/info";

                if (!string.IsNullOrEmpty(unsetFields))
                    url += $"?unsetFields={HttpUtility.UrlEncode(unsetFields)}";

                var httpRequestMessage = new HttpRequestMessage()
                {
                    Method = new HttpMethod("PATCH"),
                    Content = new StringContent(
                        JsonConvert.SerializeObject(info, Formatting.None,
                            new JsonSerializerSettings() { NullValueHandling = NullValueHandling.Ignore }),
                        Encoding.UTF8, "application/json"
                    )
                };

                var response = await SendRequest(url, httpRequestMessage)
                    .ConfigureAwait(false);
                var applicant = JsonConvert.DeserializeObject<Applicant>(ContentToString(response.Content));

                return applicant;
            });
        }

        /// <summary>
        /// It is recommended that you use this method if you not only need an applicant’s status, but also information about documents.
        /// </summary>
        /// <param name="applicantId"></param>
        /// <returns></returns>
        public Task<RequiredIdDocsStatus> GetApplicantStatusAsync(string applicantId)
        {
            return Task.Run(async () =>
            {
                var response = await SendGet($"/resources/applicants/{applicantId}/requiredIdDocsStatus")
                    .ConfigureAwait(false);

                var applicant = JsonConvert.DeserializeObject<RequiredIdDocsStatus>(ContentToString(response.Content));

                return applicant;
            });
        }

        /// <summary>
        /// You can programmatically ask us to re-check an applicant in cases where you or your user believe that our system made a mistake,
        /// or you want to request some additional checks agreed with us in advance. To do so you should explicitly move an applicant to
        /// the pending state by performing the following request.
        /// </summary>
        /// <param name="applicantId"></param>
        /// <param name="reason" description ="Status change reason"></param>
        /// <returns></returns>
        public Task<string> RequestingAnApplicantReCheckAsync(string applicantId, string reason = "")
        {
            return Task.Run(async () =>
            {
                var response = await SendPost($"/resources/applicants/{applicantId}/status/pending?reason={reason}", new HttpRequestMessage(HttpMethod.Post, _sumsubBaseUrl)).ConfigureAwait(false);
                return ContentToString(response.Content);
            });
        }

        /// <summary>
        /// You can programmatically request applicant check with flow that somehow differs from your usual checks.
        /// </summary>
        /// <param name="applicantId"></param>
        /// <param name="reasonCode" description="Code of the new flow"></param>
        /// <returns></returns>
        public Task<string> RequestingAnApplicantReCheckWithDifferentVerificationTypeAsync(string applicantId, string reasonCode)
        {
            return Task.Run(async () =>
            {
                var response = await SendPost($"/resources/applicants/{applicantId}/status/pending?reasonCode={reasonCode}", new HttpRequestMessage(HttpMethod.Post, _sumsubBaseUrl)).ConfigureAwait(false);
                return ContentToString(response.Content);
            });
        }

        /// <summary>
        /// If you are interested in receiving images that were part of the final verification, you should use this method.
        /// </summary>
        /// <param name="inspectionId" description="it's a part of an applicant"></param>
        /// <param name="imageId" description="image IDs that represent a document"></param>
        /// <returns></returns>
        public Task<DocImg> GettingDocumentImagesAsync(string inspectionId, string imageId)
        {
            return Task.Run(async () =>
            {
                var response = await SendGet($"/resources/inspections/{inspectionId}/resources/{imageId}")
                    .ConfigureAwait(false);
                byte[] bt = await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
                DocImg output = new DocImg();
                output.Content = Convert.ToBase64String(bt);
                output.Mime = response.Content.Headers.ContentType.ToString();

                return output;
            });
        }

        /// <summary>
        /// If for some reason you need to add an applicant to the blacklist, you can use this endpoint. It is necessary to add
        /// the reason for adding the applicant to the blacklist.
        /// </summary>
        /// <param name="applicantId"></param>
        /// <param name="note" description="Reason or note for the applicant added to the blacklist "></param>
        /// <returns></returns>
        public Task<Applicant> AddingAnApplicantToBlacklistAsync(string applicantId, string note)
        {
            return Task.Run(async () =>
            {
                var response = await SendPost($"/resources/applicants/{applicantId}/blacklist?note={HttpUtility.UrlEncode(note)}", new HttpRequestMessage(HttpMethod.Post, _sumsubBaseUrl)).ConfigureAwait(false);
                var applicant = JsonConvert.DeserializeObject<Applicant>(ContentToString(response.Content));

                return applicant;
            });
        }

        /// <summary>
        /// In very rare cases, it is required to change the status of the applicant to init. For example, if a user has contacted support with a
        /// request to re-pass verification. Or if the applicant has been rejected with FINAL reviewRejectType and needs to be allowed to re-upload the documents.
        /// </summary>
        /// <param name="applicantId"></param>
        /// <returns></returns>
        public Task<string> ResettingAnApplicantAsync(string applicantId)
        {
            return Task.Run(async () =>
            {
                var response = await SendPost($"/resources/applicants/{applicantId}/reset", new HttpRequestMessage(HttpMethod.Post, _sumsubBaseUrl)).ConfigureAwait(false);
                return ContentToString(response.Content);
            });
        }

        /// <summary>
        /// This method patches top-level applicant info like email, externalUserId, sourceKey, type for specified applicantId.
        /// The body must contain only those fields that you intend to change. Null fields will be ignored.
        /// </summary>
        /// <param name="applicantId"></param>
        /// <param name="externalUserId" description="New External ID for an applicant"></param>
        /// <param name="email" description="New email"></param>
        /// <param name="sourceKey" description="New sourceKey"></param>
        /// <param name="type" description="New type (individual/company)"></param>
        /// <param name="lang" description="The language in which the applicant should see result of verification"></param>
        /// <param name="delete" description="Mark deleted"></param>
        /// <returns></returns>
        public Task<Applicant> ChangingTopLevelInfoAsync(string applicantId, string externalUserId = "", string email = "", string sourceKey = "", string type = "", string lang = "", bool delete = false)
        {
            return Task.Run(async () =>
            {
                string url = $"/resources/applicants/";

                var body = new
                {
                    id = applicantId,
                    externalUserId = string.IsNullOrEmpty(externalUserId) ? null : externalUserId,
                    email = string.IsNullOrEmpty(email) ? null : email,
                    sourceKey = string.IsNullOrEmpty(sourceKey) ? null : sourceKey,
                    type = string.IsNullOrEmpty(type) ? null : type,
                    lang = string.IsNullOrEmpty(lang) ? null : lang,
                    deleted = delete
                };

                var httpRequestMessage = new HttpRequestMessage()
                {
                    Method = new HttpMethod("PATCH"),
                    Content = new StringContent(
                        JsonConvert.SerializeObject(body, Formatting.None,
                            new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }),
                        Encoding.UTF8, "application/json"
                    )
                };

                var response = await SendRequest(url, httpRequestMessage)
                    .ConfigureAwait(false);
                var applicant = JsonConvert.DeserializeObject<Applicant>(ContentToString(response.Content));
                return applicant;
            });
        }

        /// <summary>
        /// This method is intended for data import. For example, in case if you already got a lot of applicants and want to recheck or maintain data consistency.
        /// </summary>
        /// <param name="applicants"></param>
        /// <returns></returns>
        public Task<List<Applicant>> ImportApplicantsAsync(List<CreateApplicantModel> applicants)
        {
            return Task.Run(async () =>
            {
                var requestBody = new HttpRequestMessage(HttpMethod.Post, _sumsubBaseUrl)
                {
                    Content = new StringContent(
                        JsonConvert.SerializeObject(applicants, Formatting.None,
                            new JsonSerializerSettings() { NullValueHandling = NullValueHandling.Ignore }),
                        Encoding.UTF8, "application/json"
                    )
                };

                var response = await SendPost("/resources/applicants/-/ingestCompleted", requestBody)
                    .ConfigureAwait(false);
                var applicantsResp = JsonConvert.DeserializeObject<List<Applicant>>(ContentToString(response.Content));
                return applicantsResp;
            });
        }


        /// <summary>
        /// This method allows you to set a risk level for your applicant by your own criteria.
        /// </summary>
        /// <param name="applicantId"></param>
        /// <param name="riskLevel"></param>
        /// <returns></returns>
        public Task<RiskLevelResp> SetRiskLevelForTheApplicantAsync(string applicantId, RiskLevel riskLevel)
        {
            return Task.Run(async () =>
            {
                var model = new
                {
                    riskLevel = riskLevel.ToString()
                };

                var requestBody = new HttpRequestMessage(HttpMethod.Post, _sumsubBaseUrl)
                {
                    Content = new StringContent(
                        JsonConvert.SerializeObject(model, Formatting.None,
                            new JsonSerializerSettings() { NullValueHandling = NullValueHandling.Ignore }),
                        Encoding.UTF8, "application/json"
                    )
                };

                var response = await SendPost($"/resources/applicants/{applicantId}/riskLevel/entries", requestBody).ConfigureAwait(false);
                var resp = JsonConvert.DeserializeObject<RiskLevelResp>(ContentToString(response.Content));
                return resp;

            });
        }

        /// <summary>
        /// Use that method to assign custom tags to applicant profiles.
        /// </summary>
        /// <param name="applicantId"></param>
        /// <param name="tags" description="Array of custom tags strings"></param>
        /// <returns></returns>
        public Task<string> AddingCustomApplicantTagsAsync(string applicantId, List<string> tags)
        {
            return Task.Run(async () =>
            {
                var requestBody = new HttpRequestMessage(HttpMethod.Post, _sumsubBaseUrl)
                {
                    Content = new StringContent(
                        JsonConvert.SerializeObject(tags, Formatting.None,
                            new JsonSerializerSettings() { NullValueHandling = NullValueHandling.Ignore }),
                        Encoding.UTF8, "application/json"
                    )
                };

                var response = await SendPost($"/resources/applicants/{applicantId}/tags", requestBody).ConfigureAwait(false);
                return ContentToString(response.Content);
            });
        }

        public Task<string> ResetApplicantAsync(string applicantId)
        {
            return Task.Run(async () =>
            {
                var requestBody = new HttpRequestMessage(HttpMethod.Post, _sumsubBaseUrl);
                var response = await SendPost($"/resources/applicants/{applicantId}/reset", requestBody).ConfigureAwait(false);
                return ContentToString(response.Content);
            });
        }

        #endregion

        #region Webhooks

        public WebHookResult IsWebHookValid(string webhookJson)
        {
            return JsonConvert.DeserializeObject<WebHookResult>(webhookJson);
        }

        #endregion

        #region Help Methods

        private async Task<HttpResponseMessage> SendPost(string url, HttpRequestMessage requestBody)
        {
            var ts = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var signature = CreateSignature(ts, HttpMethod.Post, url, RequestBodyToBytes(requestBody));
            var oldprot = ServicePointManager.SecurityProtocol;

            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            using (var client = new HttpClient {BaseAddress = new Uri(_sumsubBaseUrl)})
            {
                client.DefaultRequestHeaders.Add("X-App-Token", _sumsubAppToken);
                client.DefaultRequestHeaders.Add("X-App-Access-Sig", signature);
                client.DefaultRequestHeaders.Add("X-App-Access-Ts", ts.ToString());

                var response = await client.PostAsync(url, requestBody.Content).ConfigureAwait(false);
                ServicePointManager.SecurityProtocol = oldprot;

                if (!response.IsSuccessStatusCode)
                {
                    // https://developers.sumsub.com/api-reference/#errors
                    // If an unsuccessful answer is received, please log the value of the "correlationId" parameter.
                    // Then perhaps you should throw the exception. (depends on the logic of your code)

                    throw new Exception(ContentToString(response.Content));
                }

                return response;
            }
        }

        private async Task<HttpResponseMessage> SendGet(string url)
        {
            long ts = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            using (var client = new HttpClient { BaseAddress = new Uri(_sumsubBaseUrl) })
            {
                client.DefaultRequestHeaders.Add("X-App-Token", _sumsubAppToken);
                client.DefaultRequestHeaders.Add("X-App-Access-Sig", CreateSignature(ts, HttpMethod.Get, url, null));
                client.DefaultRequestHeaders.Add("X-App-Access-Ts", ts.ToString());

                var response = await client.GetAsync(url).ConfigureAwait(false);

                if (!response.IsSuccessStatusCode)
                {
                    // https://developers.sumsub.com/api-reference/#errors
                    // If an unsuccessful answer is received, please log the value of the "correlationId" parameter.
                    // Then perhaps you should throw the exception. (depends on the logic of your code)

                    throw new Exception(ContentToString(response.Content));
                }

                return response;
            }
        }

        private async Task<HttpResponseMessage> SendRequest(string url, HttpRequestMessage requestBody)
        {
            var ts = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var signature = CreateSignature(ts, requestBody.Method, url, RequestBodyToBytes(requestBody));
            var oldprot = ServicePointManager.SecurityProtocol;

            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Add("X-App-Token", _sumsubAppToken);
                client.DefaultRequestHeaders.Add("X-App-Access-Sig", signature);
                client.DefaultRequestHeaders.Add("X-App-Access-Ts", ts.ToString());
                requestBody.RequestUri = new Uri(_sumsubBaseUrl + url);
                var response = await client.SendAsync(requestBody).ConfigureAwait(false);
                ServicePointManager.SecurityProtocol = oldprot;

                if (!response.IsSuccessStatusCode)
                {
                    // https://developers.sumsub.com/api-reference/#errors
                    // If an unsuccessful answer is received, please log the value of the "correlationId" parameter.
                    // Then perhaps you should throw the exception. (depends on the logic of your code)

                    throw new Exception(ContentToString(response.Content));
                }

                return response;
            }
        }

        private string CreateSignature(long ts, HttpMethod httpMethod, string path, byte[] body)
        {
            var hmac256 = new HMACSHA256(Encoding.ASCII.GetBytes(_sumsubSecretKey));

            byte[] byteArray = Encoding.ASCII.GetBytes(ts + httpMethod.Method + path);

            if (body != null)
            {
                // concat arrays: add body to byteArray
                var s = new MemoryStream();
                s.Write(byteArray, 0, byteArray.Length);
                s.Write(body, 0, body.Length);
                byteArray = s.ToArray();
            }

            var result = hmac256.ComputeHash(
                new MemoryStream(byteArray)).Aggregate("", (s, e) => s + String.Format("{0:x2}", e), s => s);

            return result;
        }

        private static string ContentToString(HttpContent httpContent)
        {
            return httpContent == null ? "" : httpContent.ReadAsStringAsync().Result;
        }

        private static byte[] RequestBodyToBytes(HttpRequestMessage requestBody)
        {
            return requestBody.Content == null ?
                new byte[] { } : requestBody.Content.ReadAsByteArrayAsync().Result;
        }

        #endregion

    }
}
