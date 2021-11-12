
import fetch from '../../services/utilities/fetch';
import Storage from '../../services/utilities/storage';

const storage = new Storage();
    
let storedRecents = storage.get("switchCRecent");
let recentCustomers;
export const selectCustomer = async (id) => {
        const res = await fetch.POSTJSON("usersLogin", {switchC:id});
		if (res.ok) {
            let obj = [];
            if (storedRecents) {
                obj = JSON.parse(storedRecents);
            }
            obj.push(id)
            storage.set("switchCRecent", JSON.stringify(obj))
            location.reload();
        }
    }
