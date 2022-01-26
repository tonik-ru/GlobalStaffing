Option Strict On

Namespace Models
    Public Class ObjectMapper

        Public Shared Function ToNftWcf(item As MintNftRequestData) As NftService.MintTaskRequest
            Dim r = New NftService.MintTaskRequest With
            {
                .ContractDate = item.ContractDate,
                .ContractNumber = item.ContractNumber,
                .ExternalId = item.ExternalId,
                .NftContract = ToNftWcf(item.NftContract),
                .TokenDistributions = item.TokenDistributions?.ConvertAll(AddressOf ToNftWcf),
                .SerialNumbers = item.SerialNumbers?.ConvertAll(AddressOf ToNftWcf),
                .WaitForResult = item.WaitForResult
            }
            Return r
        End Function

        Public Shared Function ToNftWcf(item As eNftContractType) As NftService.NftContractType
            Return DirectCast(item, NftService.NftContractType)
        End Function

        Public Shared Function ToNftWcf(item As MintTaskSerialNumber) As NftService.MintTaskSerialNumberDto
            Return New NftService.MintTaskSerialNumberDto With
            {
                .SerialNumber = item.SerialNumber
            }
        End Function

        Public Shared Function ToNftWcf(item As MintTaskTokenDistribution) As NftService.MintTaskTokenDistributionDto
            Return New NftService.MintTaskTokenDistributionDto With
            {
                .Address = item.Address,
                .Shares = item.Shares
            }
        End Function

    End Class
End Namespace