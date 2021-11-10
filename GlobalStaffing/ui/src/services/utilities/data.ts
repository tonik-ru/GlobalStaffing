import Storage from './storage'
import fetch from './fetch'

const storage = new Storage()

export default class Data {
    get(name: string) {
        let wObj = window[name];
        let lsObj = storage.get(name);
        if (wObj) {
            return wObj;
        } else if (lsObj && lsObj != "undefined") {
            return JSON.parse(lsObj)
        } else {
            return undefined;
        }
    }

    async download(actionName, arg?, options?) {
        /* options
            storageName - will replace storage name instead of default name which is taken from actionName
            scope - will look for specific object key in the response and store only this isolated object
        */
        const response = await fetch.POSTJSONSILENT(actionName, arg ? arg : {});
        if (response.ok) {
            let r = await response.json();
            if (options && options.storageName) {
                window[options.storageName] = options.scope ? r[options.scope] : r;
                storage.set(options.storageName, JSON.stringify(options.scope ? r[options.scope] : r));
            } else {
                window[actionName] = options && options.scope ? r[options.scope] : r;
                storage.set(actionName, JSON.stringify(options && options.scope ? r[options.scope] : r));
            }
            return options && options.scope ? r[options.scope] : r;
        }
    }
}
