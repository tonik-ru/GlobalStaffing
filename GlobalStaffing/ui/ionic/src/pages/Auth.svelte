<script lang="ts">
    import LoginForm from '../components/LoginForm.svelte';
    import RegisterForm from '../components/RegisterForm.svelte';
    import KYCForm from '../components/KYCForm.svelte';

	import _ from '../../../src/services/utilities/languages';
	import {src, removeURLQuery} from '../../../src/services/utilities/general';
	import {accountInformation, themeID} from '../../../src/services/utilities/stores';

	import {userLogoff, Login, LoginInterface, loginScreen, loginState} from '../../../src/components/Login/services';

    const core = new Login;

	let sessionExpired = false;

	/* REGISTER AND KYC CONDITIONS PASS */
	let registerQuery = "";
	if (window) registerQuery = window.location.search;
	if (registerQuery.indexOf("invite=") > -1 || registerQuery.indexOf("register=") > -1) {
		loginScreen("register");
	} else if (registerQuery.indexOf("reset=") > -1) {
		loginScreen("login");
		core.passResetCode = registerQuery.split("reset=")[1];
		loginState("reset");
	} else {
		loginScreen("login");
		loginState("login");
	}

	if (registerQuery.indexOf("sessionexpired=") > -1) {
		sessionExpired = true;
		removeURLQuery("sessionexpired");
	}

	let showManual2FA = false;
	let companyFilter = undefined;

	/* LOAD STATES */
	// login only if firstName exists in sessionSettings // means user is logged in already
	// if ($accountInformation.firstName && !$accountInformation.customerName) {
	// 	core.userLogin();
	// }
	// redirect back to default if login state is 200
	if ( $accountInformation.loginStatus === 200) {
		location.replace("/")
	} else if ($accountInformation.loginStatus > 0) {
		// cases: customer switch
		core.userLogin();
	} else if ($accountInformation.kycLevel != 0) {
		// reopen KYC form if kyc level not 0
		core.userLogin();
	}

	const expirationLogin = () => {
		sessionExpired = false;
	}

</script>

{#if $LoginInterface.screens.login}
    {#if $LoginInterface.states.login && !$LoginInterface.objects.loginObj && !$LoginInterface.states.reset}
        {#if sessionExpired}
			<LoginForm />
        {:else}
			{#if !$accountInformation.isLoggedIn}
			{:else}
			{/if}
        {/if}
    {/if}
{/if}
<LoginForm />