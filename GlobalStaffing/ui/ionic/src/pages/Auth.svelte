<script lang="ts">
	import { onMount } from 'svelte';

    import LoginForm from '../components/LoginForm.svelte';
    import RegisterForm from '../components/RegisterForm.svelte';
    import KYCForm from '../components/KYCForm.svelte';

	import {userLogoff, Login, LoginInterface, loginScreen, loginState, loadState, handleInvite} from '../../../src/components/Login/services';

	import _ from '../../../src/services/utilities/languages';
	import {removeURLQuery} from '../../../src/services/utilities/general';
	import {accountInformation, themeID} from '../../../src/services/utilities/stores';

    const core = new Login;
	let showManual2FA = false;
	let companyFilter = undefined;
	let sessionExpired = false;

	/* REGISTER AND KYC CONDITIONS PASS */
	let registerQuery = "";
	
	onMount(async ()=> {
		if (window) registerQuery = window.location.search;
		await loadState(registerQuery);

		/* LOAD STATES */
		
		if (!$LoginInterface.screens.invite) {
			if ( $accountInformation.loginStatus === 200 && $accountInformation.kycLevel == 0 && $accountInformation.systemState == 1) {
				// redirect back to dashboard if login state is 200
				location.replace("/")
			} else if ($accountInformation.loginStatus > 0 && $accountInformation.kycLevel == 0 && $accountInformation.systemState == 1) {
				// cases: customer switch
				core.waitingUI();
				core.userLogin();
			} else if ($accountInformation.kycLevel != 0) {
				// reopen KYC form if kyc level not 0
				core.waitingUI();
				core.userLogin();
			} else if ($accountInformation.systemState == 2) {
				// todo: show error on the login page and login form
				core.waitingUI();
				alert("System Offline");
			} else {
				if ($accountInformation.customerState == 2) {
					core.waitingUI();
					alert("Account is locked/hold");
				}
			}
		}
	
		/* HANDLE SESSION EXPIRED */
		if (registerQuery.indexOf("sessionexpired=") > -1) {
			sessionExpired = true;
			removeURLQuery("sessionexpired");
		}
		
	});

	const expirationLogin = () => {
		sessionExpired = false;
	}

</script>
<!-- {#if $LoginInterface.screens.login}
    {#if $LoginInterface.states.login && !$LoginInterface.objects.loginObj && !$LoginInterface.states.reset}
        {#if sessionExpired}
			<LoginForm />
			test1
        {:else}
			{#if !$accountInformation.isLoggedIn}
				test2
			{:else}
				test3
			{/if}
        {/if}
    {/if}
{/if}

<LoginForm /> -->