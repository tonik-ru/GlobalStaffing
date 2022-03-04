<script lang="ts">
	import { Router } from "@roxi/routify";
	import {themeID} from '../../src/services/utilities/stores';
	import { routes } from "../.routify/routes";

	// import "@ionic/core/dist/ionic/index.esm.js";
	import "@ionic/core/dist/ionic/ionic.js";
	import "@ionic/core/css/ionic.bundle.css";

</script>

<style @global>
	@import '../../public/ContentTheme/1/webapp-theme.css';
	@import '../../public/ContentTheme/1/webapp_low-theme.css';
	@import '../../public/css/bootstrap.css';
	@import '../../public/css/bootstrap_low.css';
	@import '../../public/css/tiny-date-picker.css';
	@import '../../public/css/animate.css';
	@import '../../public/css/webapp.css';
	@import '../../public/css/webapp_low.css';
	@import './assets/css/global.css';
</style>

<Router {routes} />