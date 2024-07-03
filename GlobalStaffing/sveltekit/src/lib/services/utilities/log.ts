import fetch from "./fetch";

export const logServer = async (text: string, location:string="") => {
    return await fetch.POSTJSON("WriteLog", {location:location, text:text});
}