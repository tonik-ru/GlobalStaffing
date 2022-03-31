<script lang="ts">
	import { Router } from '@roxi/routify';
	import { routes } from '../.routify/routes';

	import '@ionic/core/dist/ionic/index.esm.js';
	import '@ionic/core/dist/ionic/ionic.js';
	import '@ionic/core/css/ionic.bundle.css';
</script>

<Router {routes} />

<style @global>
	@import './assets/css/bootstrap.css';
	@import './assets/css/webapp.css';
	@import './assets/ContentTheme/1/webapp-theme.css';
	@import './assets/css/bootstrap_low.css';
	@import './assets/css/webapp_low.css';
	@import './assets/css/tiny-date-picker.css';
	@import './assets/ContentTheme/1/webapp_low-theme.css';
	@import './assets/css/animate.css';
	@import './assets/css/global.css';
</style>
