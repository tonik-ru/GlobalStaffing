import { asyncLoadScript } from '../utilities/general';

const apiKey = 'AIzaSyCu_USguL-__Ab3ZhjVuqw1xuCPSc3ydhg';

const loadPlacesLibrary = async () => {
	await asyncLoadScript(`https://maps.googleapis.com/maps/api/js?key=${apiKey}&libraries=places`);
};

let autocomplete: any;
const runPlacesAPI = async (element: any, options = {}) => {
	if (!element) return autocomplete;
	const google: any = window['google'];
	if (google) {
		options = {
			fields: ['address_component'],
		};
		if (!element.dataset.gac) {
			autocomplete = await new google.maps.places.Autocomplete(element, options);
			element.dataset.gac = true;
		}
		const randomN = Math.floor(Math.random() * 10000);
		google.maps.event.addDomListener(element, 'focus', (e: any) => {
			if (!e.target) return;
			e.target.setAttribute('autocomplete', 'new-password' + randomN);
			const pc: any = document.querySelector('.pac-container');
			if (pc) pc.classList.remove('dn-i');
        });
	}
	return autocomplete;
};

const initPlacesRun = async (addressInputID: string, callback: any, country: string) => {
    const addressElement:any = document.getElementById(addressInputID);
	if (!addressElement) return;
    autocomplete = await runPlacesAPI(addressElement);
	if (!autocomplete) return;

	if (country) {
		autocomplete.setComponentRestrictions({
			country: [country.toLowerCase()],
		});
	}
	autocomplete.addListener('place_changed', () => {
		if (country) {
			const placeObject = fillInAddress(country.toLowerCase());
			if (callback) callback(placeObject);
		}
	});
}

const initPlaces = async (addressInputID: string, callback: any, country: string) => {
	await loadPlacesLibrary();

	const addressElement:any = document.getElementById(addressInputID);
	if (!addressElement) return;
    addressElement.addEventListener('focus', ()=>initPlacesRun(addressInputID, callback, country), true);
	document.querySelector(".OBoxWrapper")?.addEventListener('scroll', (event) => {
		const p: any = document.querySelector('.pac-container');
		const targetInput = document.getElementById(addressInputID);
		if (p) {
			setTimeout(() => {
				if (targetInput) {
					const {top, height} = targetInput.getBoundingClientRect();
					const topValue = (top + height) + 'px';
					p.style.top = topValue;
				}
			}, 180);
		}
	});
};
export default initPlaces;

const fillInAddress = (country: string) => {
	const place = autocomplete.getPlace();
	const address = {
		address1: '',
		postcode: '',
		state: '',
		city: '',
	};

	if (!place) {
		address;
	}
	// Get each component of the address from the place details,
	// and then fill-in the corresponding field on the form.
	// place.address_components are google.maps.GeocoderAddressComponent objects
	// which are documented at http://goo.gle/3l5i5Mr

    // console.log(place);
	let locality = false;
	let sublocality = false;
	for (const component of place.address_components) {
		const componentType = component.types[0];

		switch (componentType) {
			case 'street_number': {
				if (address.address1) {
					if (country == 'us') {
						address.address1 = `${component.long_name} ${address.address1}`;
					} else {
						address.address1 = `${address.address1} ${component.long_name}`;
					}
				} else {
					address.address1 = `${component.long_name}`;
				}
				break;
			}

			case 'route': {
				if (country == 'us') {
					address.address1 = address.address1 + ' ' + component.long_name;
				} else {
					address.address1 = component.long_name + ' ' + address.address1;
				}
				break;
			}

			case 'postal_code': {
				address.postcode = `${component.long_name}`;
				break;
			}
			// case "postal_code_suffix": {
			// 	address.postcode = `${address.postcode}-${component.long_name}`;
			// 	break;
			// }
			case 'locality':
				address.city = component.long_name;
				address.state = component.short_name;
				locality = true;
				break;

			case 'sublocality_level_1':
				address.city = component.long_name;
				sublocality = true;
				break;

			case 'administrative_area_level_1': {
				if (country == 'us') {
					address.state = component.short_name.toUpperCase();
					if (!locality && !sublocality) {
						address.city = component.long_name;
					}
				} else {
					if (!locality && !sublocality) {
						address.city = component.long_name;
					}
					address.state = component.short_name;
				}
				break;
			}
			//   case "country":
			//     document.querySelector("#country").value = component.long_name;
			//     break;
			//   }
		}
	}

	return { address: address, place: place };
};
