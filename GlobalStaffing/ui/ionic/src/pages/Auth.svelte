<script>
    import LoginForm from '../components/LoginForm.svelte';
    import RegisterForm from '../components/RegisterForm.svelte';
    import KycForm from '../components/KycForm.svelte';

    import {userLogoff, Login, LoginInterface, loginScreen, loginState} from '../../../src/components/Login/services';
    import {src, removeURLQuery} from '../../../src/services/utilities/general';

    const core = new Login;

    let sessionExpired = false;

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

</script>

{#if $LoginInterface.screens.login}
    {#if $LoginInterface.states.login && !$LoginInterface.objects.loginObj && !$LoginInterface.states.reset}
        {#if sessionExpired}
        {:else}
        {/if}
    {/if}
{/if}
<LoginForm />