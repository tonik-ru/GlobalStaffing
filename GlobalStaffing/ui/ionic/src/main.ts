import App from './App.svelte'
import {handleInit} from '../../src/main-shared';

let firstLoad = true;
let app;

const runApp = async () => {
	await handleInit();

	app = new App({
		target: document.getElementById('app')
	})

	firstLoad = false;
}

runApp();

export default app
