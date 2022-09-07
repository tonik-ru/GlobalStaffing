export const exchangesTypes = [
    {name: "None", id: 0},
    {name: "Binance", id: 1},
    {name: "Coinbase", id: 2},
    {name: "SendWyre", id: 3},
    {name: "BitPay", id: 4},
    {name: "SendWyreExternal", value: 5},
    {name: "Kuna", id: 6},
    {name: "BinanceJE", id: 7},
];

export const accountsTypes = [
    {name: "None", id: 0},
    {name: "IncomeWallet", id: 1},
    {name: "StorageWallet", id: 2},
    {name: "InterestWalet", id: 3},
    {name: "Bank", id: 4},
    {name: "Exchange", id: 5},
    {name: "DebitCard", id: 6},
    {name: "InternalUse", id: 7},
];

export const appTypes = [
    {name: "None", id: 0},
    {name: "Wallet", id: 1},
    {name: "Bank", id: 4},
    {name: "Exchange", id: 5},
    {name: "DebitCard", id: 6},
];


export const findById = (id, array) =>{
    return array.find(e =>{ return (e.id == id)})['name'];
}