import App from './components/App.svelte';
import { get } from 'svelte/store';
import { handleInit } from './main-shared'
import {device} from './services/utilities/general'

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

    let _device = get(device);
    if (_device.desktop) {
        await import('../public/tippy').then(res => {
           //console.log("tippy imported")
       });
    }
}

runApp();

export default exportApps;



///// ROUTER VERSIONS FROM HERE DOWN-----
// import BBA from './components/BBA.svelte';
// import { get } from 'svelte/store';
// import { handleInit } from './main-shared'
// import {device} from './services/utilities/general'

// let app;
// const runApp = async () => {
//     await handleInit();
//     app= new BBA({
//        target: document.body
//    });
// }

// runApp();

// export default app;