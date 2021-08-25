/*
    execute function that replaces eval
    examples of usage:
        execute({ dataF: functionName });
        execute({ dataF: functionName, dataP: arguments });
        execute({ dataF: functionName, dataP: { value: val, element: dd } });
*/
export let dataF : any;
export let dataP : any;

export function execute(ev:any) {
    
    if (typeof ev != "undefined") {
        let element : any;
        
        if (ev.srcElement != undefined || ev.target != undefined) {
            // is DOM element
            if (ev.srcElement != undefined) {
                element = ev.srcElement;
                if (element.getAttribute("data-f") == null) {
                    if (element.closest("[data-f]")) {
                        element = element.closest("[data-f]");
                    }
                }
            } else if (ev.target != undefined) {
                element = ev.target;
                if (element.getAttribute("data-f") == null) {
                    if (element.closest("[data-f]")) {
                        element = element.closest("[data-f]");
                    }
                }
            }
            //element.classList.add("ex__targcls");
            dataF = element.getAttribute("data-f");
            dataP = element.getAttribute("data-p");
        } else {
            // object parameters
            dataF = ev.dataF.toString();
            let ndataF : any;
            let ndataP : any;
            if (ev.dataP != undefined) {
                dataP = ev.dataP;
                /* prevent fail by checking for function() and remove () leaving function name only otherwise function will return undefined when executed */
                if (dataF.indexOf("(") > -1) {
                    ndataF = dataF.split("(")[0];
                    dataF = ndataF;
                }
            } else {
                dataP = "";
                if (dataF.indexOf("(") > -1) {
                    //function('asdasd')
                    ndataF = dataF.split("(")[0];
                    ndataP = dataF.split("(")[1].split(")")[0];
                    dataF = ndataF;
                    dataP = ndataP;
                }
            }
        }
        var fnstring = dataF;
        var fn : any = window[fnstring]? window[fnstring] : "";

        var fnparams : any;

        if (Array.isArray(dataP)) {
            fnparams = dataP;
        } else {
            if (typeof dataP == "object") {
                fnparams = dataP;
            }else if (dataP.toString().indexOf(",") > -1) {
                /* split by comma ONLY OUTSIDE parenthesis */
                fnparams = dataP.split(/\,\s?(?![^\(]*\))/);
            } else {
                fnparams = [dataP];
            }
        }

        if (fnparams == null) {
            fnparams = "";
        }

        // replaces !!~!! with comma from executePost data to avoid comma parameter split issue
        for (var i = 0; i < fnparams.length; i++) {
            if (typeof fnparams[i] == "string") {
                fnparams[i] = fnparams[i].replace(/!!~!!/g, ',');
            }
        }
        /* auto convert "this" from onclick to DOM object, will only convert it you pass "this" as a part of parameters */
        if (Array.isArray(fnparams)) {
            //fnparams = fnparams.map(string => string.trim());
            fnparams = fnparams.map(function (e) {
                if (typeof e == "string") {
                    return e.trim();
                } else {
                    return e;
                }
            });
            for (var i = 0; i < fnparams.length; i++) {
                if (fnparams[i] == "this") {
                    fnparams[i] = ev.srcElement;
                }
            }
        } else if (typeof fnparams == "object") {
            Object.keys(fnparams).forEach(function (key) {
                if (fnparams[key] == "this") {
                    fnparams[key] = ev.srcElement;
                }
            });
            fnparams = [fnparams]
        }
        // is object a function?
        let fnpass = fnparams;

        // groups array of arrays into a single object with arrays inside (otherwise function apply won't pass properly all the arrays)
        // example usage: country dropdown on kyc to populate states
        // example of single object where it doesn't group: new wallet create
        if (fnparams.length > 1 && typeof fnparams[0] == 'object' && fnparams[0].constructor == Object ) { fnpass = [fnparams] }
        if (typeof fn === "function") fn.apply(null, fnpass);
    }

}
