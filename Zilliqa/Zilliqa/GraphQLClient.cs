using RestSharp;
using RestSharp.Serializers.NewtonsoftJson;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace Zilliqa
{
    public class GraphQLClient
    {
        private readonly RestClient _client;

        public GraphQLClient(string apiEndpoint)
        {
            ServicePointManager.ServerCertificateValidationCallback += (sender, cert, chain, sslPolicyErrors) => true;
            _client = new RestClient(apiEndpoint);
            _client.UseSerializer(() => new JsonNetSerializer());
        }

        private string GetBenchAddress(string address)
        {
            if (address.ToLower().StartsWith("0x"))
                return address;
            var value = Bech32Converter.DecodeBech32("zil", address);
            return "0x" + string.Concat(value.Select((byte b) => b.ToString("x2")).ToArray());
        }

        private string GetSortString(SortType sortOrder)
        {
            switch (sortOrder)
            {
                case SortType.ASC:
                    return "sort: TIMESTAMP_ASC";
                case SortType.DESC:
                    return "sort: TIMESTAMP_DESC";
            }
            return "";
        }

        public Task<GetTransactionsResponse> GetTransactionDetailsDevexApollo(string address, bool includeIncome, bool includeOutcome, SortType sortOrder = SortType.DESC, int page = 1, int perPage = 1)
        {
            if (!includeIncome && !includeOutcome)
            {
                return Task.FromResult(new GetTransactionsResponse
                {
                    data = new GetTransactionsData
                    {
                        txPagination = new Txpagination
                        {
                            items = new List<GetTransactionsItem>(),
                            pageInfo = new Pageinfo()
                        }
                    }
                });
            }

            address = GetBenchAddress(address);

            var variables = new
            {
                addr = address,
                page,
                perPage
            };
            string query = $@"
                query GetTransactions($addr: String!, $page: Int, $perPage: Int) {{
                        txPagination(
                            page: $page
                            perPage: $perPage
                            filter: {{
                                OR: [
                                    {(includeOutcome ? "{ fromAddr: $addr }" : "")}
                                    {(includeIncome ? "{ toAddr: $addr }" : "")}
                                ]
                            }}
                            {GetSortString(sortOrder)}
                        ) {{
                            count
                            items {{
                                ID
                                fromAddr
                                toAddr
                                amount
                                timestamp
                                type
                            }}
                            pageInfo {{
                                currentPage
                                perPage
                                pageCount
                                itemCount
                                hasNextPage
                                hasPreviousPage
                            }}
                        }}
                    }}";

            var requestBody = new
            {
                query,
                variables
            };
            return ExecuteRpcRequest<GetTransactionsResponse>(requestBody);
        }

        public async Task<int> GetTransactionCountDevexApollo(string address, bool includeIncome, bool includeOutcome)
        {
            if (!includeIncome && !includeOutcome) return 0;
            address = GetBenchAddress(address);

            var variables = new
            {
                addr = address
            };
            string query = $@"
                query GetTransactions($addr: String!, $page: Int, $perPage: Int) {{
                        txPagination(
                            filter: {{
                                OR: [
                                    {(includeOutcome ? "{ fromAddr: $addr }" : "")}
                                    {(includeIncome ? "{ toAddr: $addr }" : "")}
                                ]
                            }}
                        ) {{
                            count
                        }}
                    }}";

            var requestBody = new
            {
                query,
                variables
            };
            var res = await ExecuteRpcRequest<GetTransactionsResponse>(requestBody);
            return res.data.txPagination.count;
        }

        public Task<GetTransactionDetailsResponse> GetTransactionDetailsZinda(string toAddress, string fromAddress)
        {
            toAddress = GetBenchAddress(toAddress);
            fromAddress = GetBenchAddress(fromAddress);

            string query = @"
                query TxDetails($input: TransactionDetailsInput) {
                  getTransactionDetails(input: $input) {
                    list {
                      blockID
                      TxId
                      toAddress
                      fromAddress
                      tokenAddress
                      amount
                      gasAmount
                      gasPrice
                      timestamp
                    }
                  }
                }";
            var variables = new
            {
                input = new
                {
                    tokenAddress = "0x0000000000000000000000000000000000000000",
                    toAddress,
                    fromAddress,
                    filter = new
                    {
                        limit = 100
                    }
                }
            };
            var requestBody = new
            {
                query,
                variables
            };
            return ExecuteRpcRequest<GetTransactionDetailsResponse>(requestBody);
        }

        private Task<T> ExecuteRpcRequest<T>(object queryObject) where T : new()
        {
            var req = new RestRequest($"", Method.POST, DataFormat.Json);
            return ExecuteRequest<T>(req, queryObject);
        }

        public async Task<T> ExecuteRequest<T>(IRestRequest req, object body = null) where T : new()
        {
            if (body != null)
                req.AddJsonBody(body);
            var res = await _client.ExecuteAsync<T>(req).ConfigureAwait(false);
            if (res.IsSuccessful)
                return res.Data;
            throw new ApplicationException($"Http code: {res.StatusCode}, Error: {res.ErrorMessage}, Content: {res.Content}");
        }
    }

    public enum SortType
    {
        ASC,
        DESC,
        NONE
    }
}
