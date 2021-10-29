import fetch from '../utilities/fetch'

export const getCountries = async () => {
    let plaform = process.env.DEVICE;

    let store;
    if (plaform == "desktop") {
        store = localStorage.getItem("countryList");
    }
    
    let countries;
    if (store) {
        countries = JSON.parse(store);
    } else {
        const c = await fetch.POST("getCountries", {});
        countries = await c.json();
        localStorage.setItem("countryList", JSON.stringify(countries));
    }
    return countries;
}

export const getStates = async (countryCode = "US") => {
    const s = await fetch.POST("getStatesByCountry", { "code": countryCode });
    let states = await s.json()
    return states.states
}