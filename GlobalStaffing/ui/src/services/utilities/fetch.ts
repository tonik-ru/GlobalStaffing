import fullPageLoader from '../../components/loaders/FullpageLoader'

class Fetch {
    handleURL(actionName = '') {
        actionName =
            actionName.startsWith("/api/Site/") ? actionName :
                "/api/Site/" + (actionName.startsWith("/") ? actionName.split("/")[1] : actionName);

        if (window.location.origin.toLocaleLowerCase().indexOf("localhost:5555") > -1 && actionName.indexOf("globaltest") == -1) {
            actionName = "https://www.globaltest.com" + actionName;
        }
        return actionName;
    }

    static _config(config : RequestInit ={}){
        let _config : RequestInit = { // setting default values here
            method: 'POST', // *GET, POST, PUT, DELETE, etc.
            cache: 'no-cache', // *default, no-cache, reload, force-cache, only-if-cached
            credentials: 'same-origin', // include, *same-origin, omit
            headers: {
                'Content-Type': 'application/json'
            },
            redirect: 'follow', // manual, *follow, error
            referrerPolicy: 'no-referrer', // no-referrer, *no-referrer-when-downgrade, origin, origin-when-cross-origin, same-origin, strict-origin, strict-origin-when-cross-origin, unsafe-url
            //body: "" // body data type must match "Content-Type" header
        };
        let final = {..._config, ...config}
        return  final;
    }

    public POST(actionName = '', data = null, stringify = false) {
        // example of url: /api/Site/usersTransactionApprovalRules
        actionName = this.handleURL(actionName);
        if (stringify) data = JSON.stringify(data);
        return runFetch(fetch(actionName,Fetch._config({headers:{'X-Requested-With': 'XMLHttpRequest','Content-Type': 'application/x-www-form-urlencoded'},body:mapData(data)})));
    }

    public SAVEJSON(actionName='', data = null, initialObject=null) {
        actionName = this.handleURL(actionName);
        if (Array.isArray(data) && data.length == 2) {
            initialObject = data[1]; // sometimes data is sent as one array (example on Button postJson prop), take first object in array as data and second as initialdata
            data = data[0]
        }
        if (initialObject != null) { // initialObject is the object that was first loaded before editing and will be used to compare and find changes to assign update statuses
            data = compareObjects(data,initialObject);
        }
        data = JSON.stringify(data);
        return runFetch(fetch(actionName,Fetch._config({body:data})));
    }

    public POSTJSON (actionName='', data = null, stringify = true) {
        actionName = this.handleURL(actionName);
        if (stringify) data = JSON.stringify(data);
        return runFetch(fetch(actionName,Fetch._config({body:data})));
    }
    public POSTJSONSILENT (actionName='', data = null, stringify = true) {
        actionName = this.handleURL(actionName);
        if (stringify) data = JSON.stringify(data);
        return runFetch(fetch(actionName,Fetch._config({body:data})),true);
    }

    public GET (actionName='') {
        actionName = this.handleURL(actionName);
        return fetch(actionName,Fetch._config({method:"GET"}));
    }
}

function mapData(data) {
    if (data) {
        let params = typeof data == 'string' ? data : Object.keys(data).map(
            function (k) { return encodeURIComponent(k) + '=' + encodeURIComponent(data[k]) }
        ).join('&');
        return params;
    } else { return ""}
}

function findObjectByType(obj, newObj) {
    if (obj == null) return;
    let a = Object.entries(obj);
    let b = newObj != undefined ? Object.entries(newObj) : [];
    for(let i in a){
        if(a[i][1] != null && typeof a[i][1] == 'object'){
            findObjectByType(a[i][1], b[i][1]);			
        } else if(a[i][1] != null && typeof a[i][1] != 'object'){
            if (obj["status"] == undefined) break;
            if (b[i] != undefined && b[i][1] != undefined) {
                if (a[i][1] !== b[i][1]  || a.length != b.length) {
                    if (newObj["status"] != 4 && newObj["status"] != 2) { // not deleted and not new
                        newObj["status"] = 3;
                        break;
                    }
                } 
            }
        }
    }
}

const runFetch = async (f, silent?) => {
    if (!silent) {
        fullPageLoader();
    }
    let run = await f;
    if (!silent) {
        fullPageLoader(false);
    }
    return run
}

function compareObjects(newArray, initialArray) {
   let a = initialArray;
    let b = newArray;
    let isDictionary = initialArray.constructor == Object ? true : false;
    if (isDictionary) {
        a = Object.entries(initialArray);
        b = Object.entries(newArray);
    }
    for (let i in a) {
        if (a[i][1] != null && typeof a[i][1] == "object") {
            findObjectByType(a[i][1], b[i][1]);
        } else if (a[i][1] != null && typeof a[i][1] != 'object') {
            if (newArray["status"] == undefined) break;
            if (b[i] != undefined && b[i][1] != undefined) {
                if (a[i][1] !== b[i][1]  || a.length != b.length) {
                    if (newArray["status"] != 4 && newArray["status"] != 2) {  // not deleted and not new
                        newArray["status"] = 3;
                        break;
                    }
                } 
            }
        }
    }
    return newArray;
}

export default new Fetch();