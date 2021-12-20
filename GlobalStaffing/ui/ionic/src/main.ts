import App from './App.svelte';
// import {handleInit} from '../../src/main-shared';

let app;

const runApp = async () => {
	// await handleInit();

	app = new App({
		target: document.getElementById('app')
	})
}

runApp();

export default app;
