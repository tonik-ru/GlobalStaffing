import fetch from './utilities/fetch'
import baseUrl from '../config/endpoint'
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
    const response = await fetch.POST(baseUrl + "/usersTransactionApprovalRules", {})
    return await response.json()
}

export async function Save(ser) {
    const response = await fetch.POST(baseUrl + "/usersSaveCustomerApprovalRule", ser)
    return await response.json()
}