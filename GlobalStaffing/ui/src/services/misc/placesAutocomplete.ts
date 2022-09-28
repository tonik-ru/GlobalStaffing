import { asyncLoadScript } from '../utilities/general';

let apiKey = 'AIzaSyCu_USguL-__Ab3ZhjVuqw1xuCPSc3ydhg';

const loadPlacesLibrary = async () => {
	await asyncLoadScript(`https://maps.googleapis.com/maps/api/js?key=${apiKey}&libraries=places`);
};

var autocomplete;
const runPlacesAPI = async (element: any, options = {}) => {
	if (!element) return autocomplete;
	if (window['google']) {
		options = {
			fields: ['address_component'],
		};
		if (!element.dataset.gac) {
			autocomplete = await new window['google'].maps.places.Autocomplete(element, options);
			element.dataset.gac = true;
		}
		let randomN = Math.floor(Math.random() * 10000);
		window['google'].maps.event.addDomListener(element, 'focus', (e) => {
			if (!e.target) return;
			e.target.setAttribute('autocomplete', 'new-password' + randomN);
			let pc: any = document.querySelector('.pac-container');
			if (pc) pc.classList.remove('dn-i');
        });
	}
	return autocomplete;
};

const initPlacesRun = async (addressInputID: string, callback: Function, country: string) => {
    let addressElement:any = document.getElementById(addressInputID);
	if (!addressElement) return;
    autocomplete = await runPlacesAPI(addressElement);
	if (!autocomplete) return;

	if (country) {
		autocomplete.setComponentRestrictions({
			country: [country.toLowerCase()],
		});
	}
	autocomplete.addListener('place_changed', () => {
		let placeObject = fillInAddress(country ? country.toLowerCase() : undefined);
		if (callback) callback(placeObject);
	});
}

const initPlaces = async (addressInputID: string, callback: Function, country: string) => {
	await loadPlacesLibrary();

	let addressElement:any = document.getElementById(addressInputID);
	if (!addressElement) return;
    addressElement.addEventListener('focus', ()=>initPlacesRun(addressInputID, callback, country), true);
	document.querySelector(".OBoxWrapper").addEventListener('scroll', (event) => {
		const p: any = document.querySelector('.pac-container');
		const targetInput = document.getElementById(addressInputID);
		if (p) {
			setTimeout(() => {
				const {top, height} = targetInput.getBoundingClientRect();
				let topValue = (top + height) + 'px';
			  p.style.top = topValue;
			}, 180);
		}
	});
};
export default initPlaces;

const fillInAddress = (country) => {
	const place = autocomplete.getPlace();
	let address = {
		address1: '',
		postcode: '',
		state: '',
		city: '',
	};

	if (!place) {
		address: address;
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
