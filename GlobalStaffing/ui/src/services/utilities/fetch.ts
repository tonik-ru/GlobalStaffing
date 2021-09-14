class Fetch {

    handleURL(url='') {
        url = url.startsWith("/api/Site/") ? url : "/api/Site/" + url;

        if (window.location.origin.toLocaleLowerCase().indexOf("localhost:5000") > -1 && url.indexOf("globaltest") == -1) {
            url = "https://www.globaltest.com" + url;
        }
        return url;
    }

    public POST (url='', data = {}, Stringify = false) {
        // example of url: /api/Site/usersTransactionApprovalRules
        url = this.handleURL(url);
        if (Stringify)
            data = JSON.stringify(data);
        return fetch(url, {
            method: 'POST', // *GET, POST, PUT, DELETE, etc.
            mode: 'no-cors', // no-cors, *cors, same-origin
            cache: 'no-cache', // *default, no-cache, reload, force-cache, only-if-cached
            credentials: 'same-origin', // include, *same-origin, omit
            headers: {
            'X-Requested-With': 'XMLHttpRequest',
            'Content-Type': 'application/x-www-form-urlencoded'
            },
            redirect: 'follow', // manual, *follow, error
            referrerPolicy: 'no-referrer', // no-referrer, *no-referrer-when-downgrade, origin, origin-when-cross-origin, same-origin, strict-origin, strict-origin-when-cross-origin, unsafe-url
            body: mapData(data) // body data type must match "Content-Type" header
        });
    }

    public POSTJSON (url='', data = {}, Stringify = false) {
        // example of url: /api/Site/usersTransactionApprovalRules
        url = this.handleURL(url);
        if (Stringify)
            data = JSON.stringify(data);
        return fetch(url, {
            method: 'POST', // *GET, POST, PUT, DELETE, etc.
            mode: 'no-cors', // no-cors, *cors, same-origin
            cache: 'no-cache', // *default, no-cache, reload, force-cache, only-if-cached
            credentials: 'same-origin', // include, *same-origin, omit
            headers: {
            'Content-Type': 'application/json'
            },
            redirect: 'follow', // manual, *follow, error
            referrerPolicy: 'no-referrer', // no-referrer, *no-referrer-when-downgrade, origin, origin-when-cross-origin, same-origin, strict-origin, strict-origin-when-cross-origin, unsafe-url
            body: mapData(data) // body data type must match "Content-Type" header
        });
    }

    public GET (url='', data = {}, Stringify = false) {
        // example of url: /api/Site/usersTransactionApprovalRules
        url = this.handleURL(url);
        if (Stringify)
            data = JSON.stringify(data);
        return fetch(url, {
            method: 'GET', // *GET, POST, PUT, DELETE, etc.
            mode: 'no-cors', // no-cors, *cors, same-origin
            cache: 'no-cache', // *default, no-cache, reload, force-cache, only-if-cached
            credentials: 'same-origin', // include, *same-origin, omit
            headers: {
            'X-Requested-With': 'XMLHttpRequest',
            'Content-Type': 'application/x-www-form-urlencoded'
            },
            redirect: 'follow', // manual, *follow, error
            referrerPolicy: 'no-referrer', // no-referrer, *no-referrer-when-downgrade, origin, origin-when-cross-origin, same-origin, strict-origin, strict-origin-when-cross-origin, unsafe-url
            // body: mapData(data) // body data type must match "Content-Type" header
        });
    }


    // POST = (url = '', data = {}) => {    

    //     /*function mapData(data){
    //         let params = typeof data == 'string' ? data : Object.keys(data).map(
    //             function (k) { return encodeURIComponent(k) + '=' + encodeURIComponent(data[k]) }
    //         ).join('&');
    //         return params;
    //     }*/
    //     async function postData(url, data) {
    //         // Default options are marked with *
    //         return fetch(url, {
    //           method: 'POST', // *GET, POST, PUT, DELETE, etc.
    //           mode: 'no-cors', // no-cors, *cors, same-origin
    //           cache: 'no-cache', // *default, no-cache, reload, force-cache, only-if-cached
    //           credentials: 'same-origin', // include, *same-origin, omit
    //           headers: {
    //             'X-Requested-With': 'XMLHttpRequest',
    //             'Content-Type': 'application/x-www-form-urlencoded'
    //           },
    //           redirect: 'follow', // manual, *follow, error
    //           referrerPolicy: 'no-referrer', // no-referrer, *no-referrer-when-downgrade, origin, origin-when-cross-origin, same-origin, strict-origin, strict-origin-when-cross-origin, unsafe-url
    //           body: mapData(data) // body data type must match "Content-Type" header
    //         });
    //         //return response.json(); // parses JSON response into native JavaScript objects
    //       }
    //       /*postData(url, data)
    //         .then(data => {
    //             return data;
    //         });*/
    // }


}


function mapData(data) {
    let params = typeof data == 'string' ? data : Object.keys(data).map(
        function (k) {debugger; return encodeURIComponent(k) + '=' + encodeURIComponent(data[k]) }
    ).join('&');
    return params;
}


  export default new Fetch();