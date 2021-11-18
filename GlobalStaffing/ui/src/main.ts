import App from './components/App.svelte';
import Data from './services/utilities/data';
import Storage from './services/utilities/storage';
import _ from './services/utilities/languages';
import { sessionSettings, balanceChange } from './services/utilities/stores'
import { refreshToken } from './services/utilities/fetch'

let findIncluded = document.querySelectorAll("div[id^='bbaSvelte-']");
let exportApps = [];
let app : any;
let componentName : any;
let firstLoad = true;
let storage = new Storage();

const getSessionSettings = async (type?) => {
	let prevSet = await new Data().get("sessionSettings");
	let prevAvailableFunds;
	balanceChange.update(value => value = false);
	if (prevSet && prevSet.availableFunds) {
		prevAvailableFunds = prevSet.availableFunds;
	}

	let set = await new Data().download("sessionSettings", { availableFunds: true, escrow: true });
	if (set && set.tokenDt) {
		const dateNow = new Date().getTime();
		const tokenDate = new Date(set.tokenDt).getTime();
		const resultInMinutes = Math.round((tokenDate - dateNow) / 60000);
		if (resultInMinutes < 3) {
			await refreshToken();
		}
		// pass balance change store
		if (type && type == 1 && set.availableFunds != prevAvailableFunds) {
			balanceChange.update(value => value = true);
		}
		
	}
	sessionSettings.update(value => value = set);
	return set;
}

const handleInit = async () => {
	if (!firstLoad) return;

	// HANDLE SETTINGS
	
	let settings = await getSessionSettings();

	// HANDLE LANGUAGES
	let storeddictDt = storage.get("dictDt") && storage.get("dictDt") != null && storage.get("dictDt") != "undefined" ? storage.get("dictDt") : undefined;
	if (settings && settings.dictDt && storeddictDt && settings.dictDt == storeddictDt) {
		console.log("dates match")
		await _.LoadLanguage(false);
	} else {
		storage.set("dictDt", settings.dictDt);
		console.log("downloading dictionary");
		await _.LoadLanguage(true);
	}

	// 30sec REFRESH  AVAILABLE BALANCES // SESSIONSETTINGS AND SID TOKEN REFRESH THAT KEEPS SESSION ALIVE
	let refreshTmr;
	let wait = ms => new Promise(r => setTimeout(r, ms));
	let repeat = 
		(ms, func) => new Promise(
			r => (
				refreshTmr = setInterval(func, ms), 
				wait(ms).then(r)
			)
		);
	repeat(30000, () => {
		if (settings && !settings.isLoggedIn) { clearInterval(refreshTmr); return false}
		Promise.all([getSessionSettings(1)]);
	});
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
