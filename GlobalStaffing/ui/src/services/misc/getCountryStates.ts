import fetch from './../utilities/fetch'

export const getCountryStates = async (country?) => {
    let passObj = [];
    let test = process.env.DEVICE;
    console.log(test);
    
    const c = await fetch.POST("kycCountryStates", passObj);
    return c.json()
}