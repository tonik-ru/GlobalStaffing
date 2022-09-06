import fetch from './utilities/fetch'

export async function Load() {
    const response = await fetch.POST("usersTransactionApprovalRules", {})
    return await response.json()
}

export async function Save(ser) {
    const response = await fetch.POST("usersSaveCustomerApprovalRule", ser)
    return await response.json()
}