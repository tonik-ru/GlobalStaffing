import { loadScript } from "../utilities/general";

let apiKey = "AIzaSyCu_USguL-__Ab3ZhjVuqw1xuCPSc3ydhg";

const loadPlacesLibrary = async () => {
    let placesLibrary = await loadScript(`https://maps.googleapis.com/maps/api/js?key=${apiKey}&libraries=places`);
}

var autocomplete;
const runPlacesAPI = (element, options) => {
    if (!element) return autocomplete;
    if (window["google"]) {
        autocomplete = new window["google"].maps.places.Autocomplete(element, options);
        window["google"].maps.event.addDomListener(element, 'focus', e => e.target.setAttribute('autocomplete', 'new-password'));
    }
    return autocomplete;
}

export const initPlaces = async (element, callback, country?) => {
    if (!window["google"] || (window["google"] && !window["google"].maps.places)) {
        await loadPlacesLibrary();
    }
    autocomplete = runPlacesAPI(element, {})
    if (country) {
        autocomplete.setComponentRestrictions({
            country: [country],
        });
    }
	autocomplete.addListener('place_changed', fillInAddress(callback));
}

const fillInAddress = (callback) => {
	const place = autocomplete.getPlace();
	let address = {
		address1: "",
		postcode: "",
		state: "",
		locality: ""
	};

	// Get each component of the address from the place details,
	// and then fill-in the corresponding field on the form.
	// place.address_components are google.maps.GeocoderAddressComponent objects
	// which are documented at http://goo.gle/3l5i5Mr
	
	for (const component of place.address_components) {
		const componentType = component.types[0];

		switch (componentType) {
			case "street_number": {
				address.address1 = `${component.long_name} ${address.address1}`;
				break;
			}

			case "route": {
				address.address1 += component.short_name;
				break;
			}

			case "postal_code": {
				address.postcode = `${component.long_name}${address.postcode}`;
				break;
			}

			case "postal_code_suffix": {
				address.postcode = `${address.postcode}-${component.long_name}`;
				break;
			}
			case "locality":
				address.locality = component.long_name;
				break;
			case "administrative_area_level_1": {
				address.state = component.short_name;
				break;
			}
			//   case "country":
			//     document.querySelector("#country").value = component.long_name;
			//     break;
			//   }
		}
    }

    return () => callback({address: address, place: place})
}
