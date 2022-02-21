<script lang="ts">
	import { Router } from "@roxi/routify";
	
	import { routes } from "../.routify/routes";
	// import {src} from '../../src/services/utilities/general'
	// import {themeID} from '../../src/services/utilities/stores';

	// import "@ionic/core/dist/ionic/index.esm.js";
	import "@ionic/core/dist/ionic/ionic.js";
	import "@ionic/core/css/ionic.bundle.css";

	// importing will work only if ionic app placed within the same folder of svelte app
	// import '../../src/ContentTheme/1/webapp-theme.css';
	// import '../../src/ContentTheme/1/webapp_low-theme.css';
	// import '../../src/css/animate.css';
	// import '../../src/css/webapp.css';
	// import '../../src/css/webapp_low.css';
	// import '../../src/css/bootstrap.css';
	// import '../../src/css/bootstrap_low.css';
	// import '../../src/css/tiny-date-picker.css';
	// import './assets/css/global.css';

</script>

<Router {routes} />

<style @global>
	@import '../../src/ContentTheme/1/webapp-theme.css';
	@import '../../src/ContentTheme/1/webapp_low-theme.css';
	@import '../../src/css/bootstrap.css';
	@import '../../src/css/bootstrap_low.css';
	@import '../../src/css/tiny-date-picker.css';
	@import '../../src/css/animate.css';
	@import '../../src/css/webapp.css';
	@import '../../src/css/webapp_low.css';
	@import './assets/css/global.css';
</style>
