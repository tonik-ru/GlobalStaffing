// import global elements
//import Dropdown from './components/elements/Dropdown.svelte';
// import components
//import GiftCards from './components/GiftCards.svelte';

import App from './components/App.svelte';
import { downloadSettings } from './services/utilities/general';
import _ from './services/utilities/languages';

let findIncluded = document.querySelectorAll("div[id^='bbaSvelte-']");
let exportApps = [];
let app : any;
let componentName : any;
let firstLoad = true;

const handleInit = async () => {
	if (!firstLoad) return;

	// HANDLE SETTINGS
	let settings;
	if (window && !window["storeSettings"]) {
		const s = await downloadSettings();
		window["storeSettings"] = s;
		settings = s;
	}

	// HANDLE LANGUAGES
	let storedDictDate = localStorage.getItem("dictDate") && localStorage.getItem("dictDate") != null && localStorage.getItem("dictDate") != "undefined" ? localStorage.getItem("dictDate") : undefined;
	if (settings && settings.dictDate && storedDictDate && settings.dictDate == storedDictDate) {
		console.log("dates match")
		await _.LoadLanguage(false);
	} else {
		localStorage.setItem("dictDate", settings.dictDate);
		console.log("downloading dictionary");
		await _.LoadLanguage(true);
	}
}

const runApp = async () => {
	await handleInit();

	findIncluded.forEach(function (component) {
		componentName = component.id.replace("bbaSvelte-", "");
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
		dict["firstLoad"] = firstLoad;
		app = new App({
			target: component,
			props: {...dict},
		});
		firstLoad = false;
		exportApps.push(app);
	});
}

runApp();

export default exportApps;
