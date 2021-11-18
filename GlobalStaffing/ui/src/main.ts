import App from './components/App.svelte';
import { handleInit } from './main-shared'

let findIncluded = document.querySelectorAll("div[id^='bbaSvelte-']");
let exportApps = [];
let app : any;
let componentName : any;
let firstLoad = true;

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
