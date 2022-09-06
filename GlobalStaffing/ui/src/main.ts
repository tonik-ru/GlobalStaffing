import 'virtual:svg-icons-register'
import App from './App.svelte';
import { get } from 'svelte/store';
import { device } from './services/utilities/general'

const app = new App({
	target: document.body
	// props: { ...dict }
});

export default app;
