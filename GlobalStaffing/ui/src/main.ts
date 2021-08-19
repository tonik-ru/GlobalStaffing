// import global elements
//import Dropdown from './components/elements/Dropdown.svelte';
// import components
//import GiftCards from './components/GiftCards.svelte';

import App from './components/App.svelte';
import {getCookie} from './services/utilities/cookie';

let findIncluded = document.querySelectorAll("div[id^='bbaSvelte-']");
let exportApps = [];
let app : any;
let componentName : any;
let firstLoad = true;
let dictionaryVersion = typeof getCookie("dictVersion") != "undefined" && getCookie("dictVersion") != "" ? getCookie("dictVersion") : "";


findIncluded.forEach(function(component){
	componentName = component.id.replace("bbaSvelte-", "");
	const componentRoot = `./components/${componentName}.svelte`;
	let dict = {};
	const getCompAttr : any = component.attributes;
	for(let i = getCompAttr.length; i >= 0; i--) {
		if (getCompAttr[i]) {
			let ln = getCompAttr[i].localName;
			if (ln != "id" && ln != "class" && ln != "style") {
				dict[ln] = getCompAttr[i].value;
				component.removeAttribute(ln);
			}
		}
	}
	dict["component"] = componentName;
	dict["firstLoad"] = firstLoad
	app = new App({
		target: component,
		props: {...dict},
	});
	firstLoad = false;
	exportApps.push(app);
	
});
export default exportApps;
