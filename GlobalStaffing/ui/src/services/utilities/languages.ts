import fetch from './fetch';
import { setCookie } from './cookie'

class TranslationService {
    async initLoad(pull){
        // const delay = ms => new Promise(res => setTimeout(res, ms));
        // await delay(1000);
        let dictLabel = typeof window["dictLabel"] != "undefined" && window["dictLabel"] != "" ? window["dictLabel"] : "";
        if (localStorage.getItem("dictLabel") == "undefined") pull = true;
        if (dictLabel == "" || localStorage.getItem("dictLabel") == null || localStorage.getItem("dictLabel") == "undefined") {
            if (pull) {
                fetch.POST("getDictionary", {})
                .then(response => response.json())
                .then(json => {
                    window["dictLabel"] = json["1"];
                    window["dictHelp"] = json["2"];
                    window["dictError"] = json["3"];
                    localStorage.setItem("dictLabel", JSON.stringify(json["1"]));
                    localStorage.setItem("dictHelp",  JSON.stringify(json["2"]));
                    localStorage.setItem("dictError",  JSON.stringify(json["3"]));
                });
            } else {
                window["dictLabel"] = JSON.parse(localStorage.getItem("dictLabel"));
                window["dictHelp"] = JSON.parse(localStorage.getItem("dictHelp"));
                window["dictError"] = JSON.parse(localStorage.getItem("dictError"));
            }
            // let storedDictLabel = localStorage.getItem("dictLabel");
            // if (storedDictLabel == null) {
            // } else {
            //     window["dictLabel"] = JSON.parse(localStorage.getItem("dictLabel"));
            // }
        }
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
            if (dictLabel) {
                setCookie("reloadDict", "1");
            }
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
            if (dictHelp) {
                setCookie("reloadDict", "1");
            }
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
            if (dictError) {
                setCookie("reloadDict", "1");
            }
            return ".";
        }
    }

    async downloadDict(type) {
        let getDict = await this.resolveTranslation(type);
        let resp = getDict;
        if (type == "1") {
            window["dictLabel"] = resp;
            localStorage.setItem("dictLabel", JSON.stringify(resp) );
        }
    }

    async LoadLanguage(pull) {
        await this.initLoad(pull);
    }

}

export default new TranslationService();