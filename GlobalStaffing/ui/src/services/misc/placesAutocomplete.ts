import { loadScript } from "../utilities/general";

let apiKey = "AIzaSyCu_USguL-__Ab3ZhjVuqw1xuCPSc3ydhg";

export const loadPlacesLibrary = async () => {
    let placesLibrary = await loadScript(`https://maps.googleapis.com/maps/api/js?key=${apiKey}&libraries=places`);
}

export const runPlacesAPI = (element, options) => {
    let autocomplete;
    if (!element) return autocomplete;
    if (window["google"]) {
        autocomplete = new window["google"].maps.places.Autocomplete(element, options);
        window["google"].maps.event.addDomListener(element, 'focus', e => e.target.setAttribute('autocomplete', 'new-password'));
    }
    return autocomplete;
}