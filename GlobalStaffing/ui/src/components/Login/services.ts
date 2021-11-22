import fetch from '../../services/utilities/fetch';
import Storage from '../../services/utilities/storage';

const storage = new Storage();

export const userLogoff = async () => {
    let passObj = {};
    passObj["lauc"] = storage.getCookie("lauc");
    passObj["lld"] = storage.getCookie("lld");
    passObj["switch"] = false;
    const response = await fetch.POSTJSON("usersLogoff", passObj);
    storage.deleteCookie("lauc");
    storage.remove("bbMenus");
    //loginObj = undefined;
    location.reload();
}

export const switchUser = async () => {
     let passObj = {};
    passObj["lauc"] = storage.getCookie("lauc");
    passObj["lld"] = storage.getCookie("lld");
    passObj["switch"] = true
    const response = await fetch.POSTJSON("usersLogoff", passObj);
    storage.remove("bbMenus");
    location.reload();
}