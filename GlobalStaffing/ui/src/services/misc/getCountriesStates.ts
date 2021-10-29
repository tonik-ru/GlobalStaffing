import fetch from '../utilities/fetch'
import Storage from '../utilities/storage'

export const getCountries = async () => {
    let stored = Storage.get("countryList");
    let countries = stored ? JSON.parse(stored) : undefined;
    if (!countries) {
        const c = await fetch.POST("getCountries", {});
        countries = await c.json();
        Storage.set("countryList", JSON.stringify(countries))
    }
    return countries;
}

export const getStates = async (countryCode = "US") => {
    const s = await fetch.POST("getStatesByCountry", { "code": countryCode });
    let states = await s.json()
    return states.states
}