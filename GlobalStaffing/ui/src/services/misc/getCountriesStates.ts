import fetch from '../utilities/fetch'

export const getCountries = async () => {
    let test = process.env.DEVICE;
    console.log(test);
    
    const c = await fetch.POST("getCountries", {});
    return c.json()
}

export const getStates = async (countryCode = "US") => {
    const s = await fetch.POST("getCountries", {"countryCode": countryCode});
    return s.json()
}