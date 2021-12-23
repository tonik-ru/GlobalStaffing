<script lang="ts">
	import { onMount } from 'svelte';

    import LoginForm from '../components/LoginForm.svelte';
    import RegisterForm from '../components/RegisterForm.svelte';
    import KYCForm from '../components/KYCForm.svelte';

	import {userLogoff, Login, LoginInterface, loginScreen, loginState, loadState, handleInvite} from '../../../src/components/Login/services';

	import _ from '../../../src/services/utilities/languages';
	import {src, removeURLQuery} from '../../../src/services/utilities/general';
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
				core.waitingUI();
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

<!-- ##################### -->

{#if $LoginInterface.screens.login || $LoginInterface.screens.invite}
	<!-- INVITE ENTRY -->
	{#if $LoginInterface.screens.invite && $accountInformation.loginStatus == 0}
	{/if}

	<!-- LOGIN FORM -->
	{#if $LoginInterface.states.login && !$LoginInterface.objects.loginObj && !$LoginInterface.states.reset}
	{/if}

	<!-- 2FA -->
	{#if $LoginInterface.objects.loginObj && $LoginInterface.states.enter2fa}
	{/if}
	{#if $LoginInterface.objects.loginObj && $LoginInterface.states.create2fa}
	{/if}

	<!-- SELECT COMPANY -->
	{#if $LoginInterface.objects.loginObj && $LoginInterface.objects.companyList && $LoginInterface.states.customers}
	{/if}

	<!-- SECURITY QUESTIONS -->
	{#if $LoginInterface.objects.loginObj && $LoginInterface.states.questions}
	{/if}

	<!-- RESET PASSWORD -->
	{#if $LoginInterface.states.reset}
	{/if}
	{#if $LoginInterface.states.recover}
	{/if}
{/if}
{#if $LoginInterface.screens.register ||  $LoginInterface.screens.kyc}
{/if}