import fetch from '../utilities/fetch';

class TranslationService {
    private cacheSet: boolean = false;
    async initLoad(){
        // const delay = ms => new Promise(res => setTimeout(res, ms));
        // await delay(1000);
        let dictLabel = window["dictLabel"] ? window["dictLabel"] : "";
        if (dictLabel == "") {
            fetch.POST("/api/Site/getDictionary", {})
            .then(response => response.json())
            .then(json => {
                window["dictLabel"] = json["1"];
                window["dictHelp"] = json["2"];
                window["dictError"] = json["3"];
            });
            // let storedDictLabel = localStorage.getItem("dictLabel");
            // if (storedDictLabel == null) {
            // } else {
            //     window["dictLabel"] = JSON.parse(localStorage.getItem("dictLabel"));
            // }
        }
    }
    async resolveTranslation(type) {
        let getDict = await fetch.POST("/api/Site/getDictionary", {type:type});
        let getDictResp = await getDict.json();
        return getDictResp;
    }

    GetLabel(key) {
        let dictLabel = window["dictLabel"] ? window["dictLabel"] : "";
        if(typeof dictLabel == "object" && typeof dictLabel[key] != "undefined"){
            console.log("from window variable: " + window["dictLabel"][key])
            return dictLabel[key];
        } else {
            return ".";
            // await this.downloadDict(1);
            // dictLabel = window["dictLabel"];
            // if (typeof dictLabel[key] != "undefined") {
            //     return dictLabel[key];
            // }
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

    async LoadLanguage() {
        await this.initLoad();
    }

}

export default new TranslationService();