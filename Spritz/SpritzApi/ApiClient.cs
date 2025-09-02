using GraphQL;
using GraphQL.Client.Http;
using GraphQL.Client.Serializer.Newtonsoft;
using Spritz.GraphQL;
using SpritzApi;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace SpritzApiClient
{
    public class ApiClient
    {
        private string _integrationKey;
        private string _apiKey;
        private string _apiEndpoint;

        public ApiClient(string apiEndpoint, string integrationKey, string apiKey)
        {
            _apiEndpoint = apiEndpoint;
            _integrationKey = integrationKey;
            _apiKey = apiKey;
        }

        public void SetApiKey(string apiKey)
        {
            _apiKey = apiKey;
        }

        private GraphQLHttpClient GetGraphQLHttpClient()
        {
            var graphQLClient = new GraphQLHttpClient(_apiEndpoint, new NewtonsoftJsonSerializer());
            graphQLClient.HttpClient.DefaultRequestHeaders.Add("X-INTEGRATION-KEY", _integrationKey);
            if (_apiKey != null)
                graphQLClient.HttpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {_apiKey}");
            return graphQLClient;
        }

        private async Task<GraphQLResponse<Query>> ExecuteQuery(string query)
        {
            var graphQLClient = GetGraphQLHttpClient();
            var r = await graphQLClient.SendQueryAsync<Query>(new GraphQLRequest { Query = query }).ConfigureAwait(false);
            if (r.Errors != null && r.Errors.Any())
                throw new ApplicationException(String.Join(Environment.NewLine, r.Errors.Select(x => x.Message)));
            return r;
        }

        private Task<GraphQLResponse<Query>> ExecuteQuery(QueryQueryBuilder builder)
        {
            string query = builder.Build();
            return ExecuteQuery(query);
        }

        private async Task<GraphQLResponse<Mutation>> ExecuteMutation(MutationQueryBuilder builder)
        {
            var graphQLClient = GetGraphQLHttpClient();
            string query = builder.Build();
            var r = await graphQLClient.SendMutationAsync<Mutation>(new GraphQLRequest { Query = query }).ConfigureAwait(false);
            if (r.Errors != null && r.Errors.Any())
                throw new ApplicationException(String.Join(Environment.NewLine, r.Errors.Select(x => x.Message)));
            return r;
        }

        private async Task<List<BillInstitution>> PopularBillInstitutions()
        {
            var builder = new QueryQueryBuilder()
                 .WithPopularUsBillInstitutions(new PayableAccountInstitutionQueryBuilder()
                    .WithAllFields()
                    .WithBillInstitutionFragment(new BillInstitutionQueryBuilder()
                        .WithAllFields()));

            var query = builder.Build(Formatting.Indented);

            var r1 = await ExecuteQuery(query).ConfigureAwait(false);
            return r1.Data.PopularUsBillInstitutions.OfType<BillInstitution>().ToList();
        }

        private async Task<List<BillInstitution>> FindBillInstitutionsImp(string searchTerm, BillType? billType)
        {
            var builder = new QueryQueryBuilder()
                    .WithSearchUsBillInstitutions(new BillInstitutionQueryBuilder()
                        .WithAllFields()
                        .ExceptCreatedAt()
                        ,
                    searchTerm, billType);

            var query = builder.Build(Formatting.Indented);

            var r1 = await ExecuteQuery(query).ConfigureAwait(false);
            return r1.Data.SearchUsBillInstitutions.ToList();
        }


        public Task<List<BillInstitution>> FindBillInstitutions(string searchTerm, BillType? billType = null)
        {
            if (string.IsNullOrEmpty(searchTerm))
                return PopularBillInstitutions();
            else
                return FindBillInstitutionsImp(searchTerm, billType);
        }

        public async Task<List<BankAccount>> ListBankAccounts()
        {
            var builder = new QueryQueryBuilder()
                 .WithBankAccounts(new BankAccountQueryBuilder()
                     .WithAllScalarFields()
                     .ExceptProvider()
                     .WithBankAccountDetails(new BankAccountDetailsQueryBuilder()
                         .WithUsBankAccountDetailsFragment(new UsBankAccountDetailsQueryBuilder()
                             .WithRoutingNumber()))
                     .WithInstitution(new PayableAccountInstitutionQueryBuilder()
                         .WithAllScalarFields()));

            var query = builder.Build(Formatting.Indented);

            var r1 = await ExecuteQuery(query).ConfigureAwait(false);
            return r1.Data.BankAccounts.ToList();
        }

        public async Task<Bill> CreateBillAccount(string institutionId, string accountNumber)
        {
            var createBillAccountMut = new MutationQueryBuilder()
                .WithAddUsBill(
                    new BillQueryBuilder().WithId(),
                    accountNumber, institutionId);

            var r1 = await ExecuteMutation(createBillAccountMut).ConfigureAwait(false);
            return r1.Data.AddUsBill;
        }

        public async Task<List<Bill>> ListBillAcconts()
        {
            var builder = new QueryQueryBuilder()
                 .WithBills(new BillQueryBuilder()
                     .WithAllScalarFields()
                     .ExceptProvider()
                     .WithInstitution(new PayableAccountInstitutionQueryBuilder().WithAllScalarFields()));

            var query = builder.Build(Formatting.Indented);

            var r1 = await ExecuteQuery(query).ConfigureAwait(false);
            return r1.Data.Bills.ToList();
        }

        public async Task<CreateUserResponseDto> CreateUser(string email)
        {
            var client = GetGraphQLHttpClient();
            var url = new Uri(new Uri(_apiEndpoint), "/users/integration");
            var jo = new { email = email };
            var r1 = await client.HttpClient.PostAsync(url, new StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(jo), Encoding.UTF8, "application/json")).ConfigureAwait(false);
            var contentStr = await r1.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (r1.IsSuccessStatusCode)
                return Newtonsoft.Json.JsonConvert.DeserializeObject<CreateUserResponseDto>(contentStr);

            throw new ApplicationException(contentStr);
        }

        public async Task<User> GetCurrentUser()
        {
            var userQ = new QueryQueryBuilder()
                 .WithMe(new UserQueryBuilder().WithAllScalarFields().ExceptGrowsurfId()
                    /*.WithKycStatus(new KycStatusQueryBuilder().WithAllFields())*/)
                 .Build();

            var r1 = await ExecuteQuery(userQ).ConfigureAwait(false);
            return r1.Data.Me;
        }

        public async Task<UsedAndVerification> GetCurrentUserAndVerification()
        {
            var userQ = new QueryQueryBuilder()
                 .WithMe(new UserQueryBuilder().WithAllScalarFields().ExceptGrowsurfId())
                 .WithVerification(new VerificationQueryBuilder()
                    .WithUserId()
                    .WithIdentity(new IdentityModuleQueryBuilder().WithAllScalarFields()))
                 .Build();

            var r1 = await ExecuteQuery(userQ).ConfigureAwait(false);
            return new UsedAndVerification { User = r1.Data.Me, Verification = r1.Data.Verification };
        }

        public async Task<Verification> GetUserVerification()
        {
            var userVerificationQ = new QueryQueryBuilder()
                .WithVerification(new VerificationQueryBuilder()
                    .WithUserId()
                    .WithIdentity(new IdentityModuleQueryBuilder().WithAllScalarFields()))
                .Build();

            var r1 = await ExecuteQuery(userVerificationQ).ConfigureAwait(false);
            return r1.Data.Verification;
        }

        public async Task<List<User>> ListUsers()
        {
            var builder = new QueryQueryBuilder()
                 .WithGetUsers(new UserQueryBuilder()
                     .WithAllScalarFields());

            var query = builder.Build(Formatting.Indented);

            var r1 = await ExecuteQuery(query).ConfigureAwait(false);
            return r1.Data.GetUsers.ToList();
        }

        public async Task<BankAccount> CreateUsBankAccount(UsBankAccountInput req)
        {
            var createMut = new MutationQueryBuilder()
                .WithCreateUsBankAccount(
                    new BankAccountQueryBuilder().WithAllScalarFields().ExceptProvider(),
                    req);

            var r1 = await ExecuteMutation(createMut).ConfigureAwait(false);
            return r1.Data.CreateUsBankAccount;
        }

        public async Task<DirectPayment> CreatePaymentRequest(string accountId, decimal amount, string network, string tokenAddress, bool isTest, string paymentNote)
        {
            var createPRMut = new MutationQueryBuilder()
                .WithCreateDirectPayment(
                    new DirectPaymentQueryBuilder().WithAllScalarFields()
                        .ExceptTotalTargetCurrencyAmount(),
                    new CreateDirectPaymentInput()
                    {
                        //Provider = AccountProvider.Checkbook,
                        AccountId = accountId,
                        Amount = amount,
                        Network = network,
                        TokenAddress = tokenAddress,
                        PaymentNote = paymentNote
                    });

            var r1 = await ExecuteMutation(createPRMut).ConfigureAwait(false);
            return r1.Data.CreateDirectPayment;
        }

        public async Task<PaymentParams> GetDirectPaymentParams(string paymentId, decimal amount, string network, string tokenAddress)
        {
            var builder = new QueryQueryBuilder()
               .WithSpritzPayParams(new PaymentParamsQueryBuilder().WithAllScalarFields(),
                    network, paymentId, amount, tokenAddress);

            var r1 = await ExecuteQuery(builder).ConfigureAwait(false);
            return r1.Data.SpritzPayParams;
        }

        public async Task<Payment> GetPaymentRequest(string paymentId)
        {
            var builder = new QueryQueryBuilder()
                .WithPaymentForPaymentRequest(new PaymentQueryBuilder().WithAllScalarFields(),
                paymentId);

            var r1 = await ExecuteQuery(builder).ConfigureAwait(false);
            return r1.Data.PaymentForPaymentRequest;
        }

        public async Task<ICollection<DirectPayment>> ListPaymentRequests()
        {
            var builder = new QueryQueryBuilder()
                .WithDirectPayments(new DirectPaymentQueryBuilder().WithAllScalarFields());

            var r1 = await ExecuteQuery(builder).ConfigureAwait(false);
            return r1.Data.DirectPayments;
        }

        public async Task<decimal> EstimateTransaction(string accountId, decimal amount, string network, string token = null)
        {
            var builder = new QueryQueryBuilder()
                .WithTransactionPrice(accountId, network, amount, token);

            var r1 = await ExecuteQuery(builder).ConfigureAwait(false);
            return r1.Data.TransactionPrice ?? 0;
        }

        public async Task<decimal> EstimateTransactionInput(decimal amount, string accountId, string network = null, string token = null)
        {
            var builder = new QueryQueryBuilder()
                .WithEstimateTransactionInput(amount, accountId, token, network);

            var r1 = await ExecuteQuery(builder).ConfigureAwait(false);
            return r1.Data.EstimateTransactionInput ?? 0;
        }

        public async Task RequestKey(string email)
        {
            var client = GetGraphQLHttpClient();
            var url = new Uri(new Uri(_apiEndpoint), "/users/request-key");
            var jo = new { email };
            var r1 = await client.HttpClient.PostAsync(url, new StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(jo), Encoding.UTF8, "application/json")).ConfigureAwait(false);
            var contentStr = await r1.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (r1.IsSuccessStatusCode)
                return;

            throw new ApplicationException(contentStr);
        }

        public async Task<CreateUserResponseDto> ValidateKey(string email, string otp)
        {
            var client = GetGraphQLHttpClient();
            var url = new Uri(new Uri(_apiEndpoint), "/users/validate-key");
            var jo = new { email, otp };
            var r1 = await client.HttpClient.PostAsync(url, new StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(jo), Encoding.UTF8, "application/json")).ConfigureAwait(false);
            var contentStr = await r1.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (r1.IsSuccessStatusCode)
                return Newtonsoft.Json.JsonConvert.DeserializeObject<CreateUserResponseDto>(contentStr);

            throw new ApplicationException(contentStr);
        }
    }
}