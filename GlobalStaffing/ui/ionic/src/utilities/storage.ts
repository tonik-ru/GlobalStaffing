import { Storage } from '@ionic/storage';

// let mobStorage = null;

// ( async() => {
//     let storage = new Storage();
//     mobStorage = await storage.create();
// })();

// const m_set = async (key, value, days = null) => {
//     if(mobStorage && !days){
//         await mobStorage.set(key, value);
//     }
//     if(mobStorage && days){
//         let _days = Date.now() + (86400000 * days);
//         await mobStorage.set(key, JSON.stringify({value, expire: _days}) );
//     }
    
// }

// const m_get = async (key) => {
//     if(mobStorage){
//         let value = await mobStorage.get(key);
//         if(value && value.expire){
//             if(value.expire > Date.now()){
//                 return await mobStorage.get(key);
//             }else{
//                 await mobStorage.remove(key);
//                 return null;
//             }
//         }
//         return value;
//     }

// }

// const m_remove = async (key) => {
//     if(mobStorage){
//         await mobStorage.remove(key);
//     }
// }

// export {m_set, m_get, m_remove}

const store = new Storage();

(async () => {
    await store.create();
})();

export default class StorageService {
    private storage;
    constructor() {
        this.storage = store;
    }

    set(key, value, days = null) {
        if(!days){
            this.storage.set(key, value);
        }
        if(days){
            let _days = Date.now() + (86400000 * days);
            this.storage.set(key, JSON.stringify({value, expire: _days}) );
        }
    }

    get(key) {
        // WE CAN'T USE THIS AS IT WILL RETURN A PROMISE
        // let value = this.storage.get(key);
        // if(value && this.isJson(value)){
        //     if(value.expire > Date.now()){
        //         return this.storage.get(key);
        //     }else{
        //         this.storage.remove(key);
        //         return null;
        //     }
        // }
        return this.storage.get(key);
    }

    remove(key) {
        return this.storage.remove(key);
    }

    isJson(str) {
        try {
            JSON.parse(str);
        } catch (e) {
            return false;
        }
        return true;
    }

}
