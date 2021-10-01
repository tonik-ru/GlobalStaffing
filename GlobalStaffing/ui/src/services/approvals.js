import fetch from './utilities/fetch'

// class Init {
// }

// export class Load {
//     async loadComponent() {
//         const response = await fetch.POST("/api/Site/usersTransactionApprovalRulessss", {})
//         return await response.json()
//     }
// }

// export default new Init();


export async function Load() {
    const response = await fetch.POST("/api/Site/usersTransactionApprovalRules", {})
    return await response.json()
}

export async function Save(ser) {
    const response = await fetch.POST("/api/Site/usersSaveCustomerApprovalRule", ser)
    return await response.json()
}