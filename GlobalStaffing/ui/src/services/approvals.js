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


async function Load() {
    const response = await fetch.POST("/api/Site/usersTransactionApprovalRules", {})
    return await response.json()
}
  
  export {Load};