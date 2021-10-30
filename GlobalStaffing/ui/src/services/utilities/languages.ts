import fetch from './fetch';

class TranslationService {
    async initLoad(pull) {
        let dictLabel = typeof window["dictLabel"] != "undefined" && window["dictLabel"] != "" ? window["dictLabel"] : "";
        let dictHelp = typeof window["dictHelp"] != "undefined" && window["dictHelp"] != "" ? window["dictHelp"] : "";
        let dictError = typeof window["dictError"] != "undefined" && window["dictError"] != "" ? window["dictError"] : "";
        if (!localStorage.getItem("dictLabel") || localStorage.getItem("dictLabel") == "undefined") pull = true;
        if (!localStorage.getItem("dictHelp") || localStorage.getItem("dictHelp") == "undefined") pull = true;
        if (!localStorage.getItem("dictError") || localStorage.getItem("dictError") == "undefined") pull = true;

        if (dictLabel && dictHelp && dictError && !pull) return;

        if (pull) {
            fetch.POST("getDictionary").then(res => res.json()).then(r => {
                window["dictLabel"] = r["1"];
                window["dictHelp"] = r["2"];
                window["dictError"] = r["3"];
                localStorage.setItem("dictLabel", JSON.stringify(r["1"]));
                localStorage.setItem("dictHelp", JSON.stringify(r["2"]));
                localStorage.setItem("dictError", JSON.stringify(r["3"]));
            });
        } else {
            window["dictLabel"] = JSON.parse(localStorage.getItem("dictLabel"));
            window["dictHelp"] = JSON.parse(localStorage.getItem("dictHelp"));
            window["dictError"] = JSON.parse(localStorage.getItem("dictError"));
        }

        // if (dictLabel == "" || localStorage.getItem("dictLabel") == null || localStorage.getItem("dictLabel") == "undefined") {
        //     if (pull) {
        //         fetch.POST("getDictionary").then(res => res.json()).then(r => {
        //             window["dictLabel"] = r["1"];
        //             window["dictHelp"] = r["2"];
        //             window["dictError"] = r["3"];
        //             localStorage.setItem("dictLabel", JSON.stringify(r["1"]));
        //             localStorage.setItem("dictHelp",  JSON.stringify(r["2"]));
        //             localStorage.setItem("dictError", JSON.stringify(r["3"]));
        //         });
        //         // const delay = ms => new Promise(res => setTimeout(res, ms));
        //         // await delay(3000);
        //     } else {
                
        //     }
        // }
    }
    async resolveTranslation(type) {
        let getDict = await fetch.POST("getDictionary", {type:type});
        let getDictResp = await getDict.json();
        return getDictResp;
    }

    GetLabel(key) {
        let dictLabel = window["dictLabel"] ? window["dictLabel"] : "";
        let k = key.toLocaleLowerCase();
        if(typeof dictLabel == "object" && typeof dictLabel[k] != "undefined"){
            //console.log("from window variable: " + window["dictLabel"][key])
            return dictLabel[k];
        } else {
            // if (dictLabel) {
            //     setCookie("reloadDict", "1");
            // }
            return ".";
        }
    }

    GetHelp(key) {
        let dictHelp = window["dictHelp"] ? window["dictHelp"] : "";
        let k = key.toLocaleLowerCase();
        if(typeof dictHelp == "object" && typeof dictHelp[k] != "undefined"){
            //console.log("from window variable: " + window["dictLabel"][key])
            return dictHelp[k];
        } else {
            // if (dictHelp) {
            //     setCookie("reloadDict", "1");
            // }
            return ".";
        }
    }

    GetError(key) {
        let dictError = window["dictError"] ? window["dictError"] : "";
        let k = key.toLocaleLowerCase();
        if(typeof dictError == "object" && typeof dictError[k] != "undefined"){
            //console.log("from window variable: " + window["dictLabel"][key])
            return dictError[k];
        } else {
            // if (dictError) {
            //     setCookie("reloadDict", "1");
            // }
            return ".";
        }
    }

    async LoadLanguage(pull) {
        await this.initLoad(pull);
    }

}

export default new TranslationService();