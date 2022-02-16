<script lang="ts">
	import { Router } from "@roxi/routify";
	import { routes } from "../.routify/routes";

	// import "@ionic/core/dist/ionic/index.esm.js";
	import "@ionic/core/dist/ionic/ionic.js";
	import "@ionic/core/css/ionic.bundle.css";

	// importing will work only if ionic app placed within the same folder of svelte app
	import '../../src/css/animate.css';
	import '../../src/css/bootstrap_low.css';
	import '../../src/css/bootstrap.css';
	import '../../src/css/tiny-date-picker.css';
	import '../../src/css/webapp_low.css'
	import '../../src/css/webapp.css';
	import './assets/css/global.css';

</script>

<Router {routes} />

<style @global>
</style>
