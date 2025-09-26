<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { accountInformation, themeID, themeData } from '$lib/services/utilities/stores';
	import { Button } from '$lib/services/elements';
	import { device, isProduction, contentTheme } from '$lib/services/utilities/general';
	import { getParam } from '$lib/services/utilities/urls';
	import { userLogoff, forceuserLogoff, Login, LoginInterface, loadState, RegisterInterface, loginStateSwitch, type LoginURLObject } from './services';
	import { onMount } from 'svelte';
	import { ModalCreate } from '../modals/modalHandler';
	import { goto } from '$app/navigation';
	import { eLoginStates, eLoginStatus } from '$lib/services/misc/types';

	import Register from './Register.svelte';
	import KYC from './KYC.svelte';
	import topPageLoader from '../loaders/topPageLoader';
	import LoginInvite from './components/LoginInvite.svelte';
	import LoginForm from './components/LoginForm.svelte';
	import Enter2Fa from './components/Enter2FA.svelte';
	import Create2Fa from './components/Create2FA.svelte';
	import Company from './components/Company.svelte';
	import Questions from './components/Questions.svelte';
	import ResetPassword from './components/ResetPassword.svelte';
	import RecoverPassword from './components/RecoverPassword.svelte';
	import TempPassword from './components/TempPassword.svelte';
	import PasskeyOffer from './components/PasskeyOffer.svelte';
	import PasskeyCreateSuccessful from './components/PasskeyCreateSuccessful.svelte';
	import PasskeyGet from './components/PasskeyGet.svelte';
	import Portal from 'svelte-portal';
	import SpinLoader from '../loaders/SpinLoader.svelte';
	import { helloBar } from '../elements/services';
	import BBALoader from '../loaders/BBALoader.svelte';

	export let URL = {} as LoginURLObject;
	const core = new Login();
	const modalCreate = new ModalCreate();

	let isMounted = false;
	let main: HTMLElement;

	onMount(async () => {
		topPageLoader({ open: true, lock: true });
		let proceed = await loadState({ params: URL.params, url: URL.url });
		if (proceed) {
			if (!$accountInformation) return;
			/* LOAD STATES */
			if ($accountInformation.loginStatus === eLoginStatus.Success) {
				const permission = URL?.params['permission'];
				if (permission === '0') {
					await core.waitingUI();
					await userLogoff({ auto: false, refresh: false });
					modalCreate.modalKind = 'error';
					modalCreate.modalTitle = 'No Permissions To Access Account';
					modalCreate.modalOpen = true;
					modalCreate.create();
					await loadState({ params: URL.params, url: URL.url });
					return;
				}
			}
			if (!$LoginInterface.screens.invite && !$LoginInterface.screens.kyc && !$LoginInterface.screens.register) {
				if ($accountInformation.loginStatus === eLoginStatus.Success && $accountInformation.kycLevel == 0 && $accountInformation.systemState == 1) {
					// redirect back to dashboard if login state is 200
					await core.waitingUI();
					goto('/');
					// location.replace('/');
				} else if ($accountInformation.loginStatus !== eLoginStatus.None && $accountInformation.kycLevel == 0 && $accountInformation.systemState == 1) {
					// cases: customer switch
					await core.waitingUI();
					await core.userLogin();
				} else if (
					!$accountInformation.isLoggedIn &&
					$accountInformation.loginStatus !== eLoginStatus.None &&
					$accountInformation.loginStatus !== eLoginStatus.Success &&
					$accountInformation.uid &&
					$accountInformation.systemState == 1
				) {
					// state in the middle
					await core.waitingUI();
					await core.userLogin();
				} else if ($accountInformation.kycLevel != 0) {
					// reopen KYC form if kyc level not 0
					await core.userLogin();
				} else if ($accountInformation.systemState == 2) {
					// todo: show error on the login page and login form
					await core.waitingUI();
					await $helloBar.open({ open: true, message: 'System Offline', type: 'error' });
					// alert('System Offline');
				} else {
					if ($accountInformation.customerState == 2) {
						await core.waitingUI();
						await $helloBar.open({ open: true, message: 'Account is locked / on hold', type: 'error' });
						// alert('Account is locked/hold');
					}
				}
			}
		}

		topPageLoader({ open: false });
		isMounted = true;
	});

	const handleCancel = async (state: string) => {
		await core.resetLoginScreen();
		if (state == 'kyc') {
			goto('/');
		} else if (state == 'register') {
			if (getParam('invite')) {
				let inviteKey = getParam('invite') || '';
				goto(`/login?`);
			} else {
				goto('/login');
			}
		}
	};

	$: pageAlignment = 'jc-c';
	// $: if ($device.desktop) {
	// 	pageAlignment = 'jc-c';
	// } else {
	// 	if (main && main.scrollHeight > $device.height) {
	// 		pageAlignment = 'jc-s';
	// 	} else if ($LoginInterface.screens.login) {
	// 		if ($LoginInterface.state === eLoginStates.Create2fa || $LoginInterface.state === eLoginStates.Questions) {
	// 			pageAlignment = 'jc-s';
	// 		}
	// 	} else if (
	// 		!$LoginInterface.screens.login &&
	// 		!$LoginInterface.screens.invite &&
	// 		!$LoginInterface.screens.kyc &&
	// 		!$LoginInterface.screens.register &&
	// 		!$LoginInterface.screens.kyc &&
	// 		!$LoginInterface.state
	// 	) {
	// 		pageAlignment = 'jc-c';
	// 	} else if ($LoginInterface.screens.register) {
	// 		if ($RegisterInterface.states.terms) {
	// 			pageAlignment = 'jc-c';
	// 		} else {
	// 			pageAlignment = 'jc-s';
	// 		}
	// 	} else if ($LoginInterface.screens.kyc) {
	// 		pageAlignment = 'jc-s';
	// 	} else {
	// 		pageAlignment = 'jc-c';
	// 	}
	// }
</script>

{#if isMounted}
	<main
		id="loginMain"
		bind:this={main}
		data-st={$LoginInterface.state}
		class:full-height={!$device.desktop}
		class="d-flex ns ai-c z2 {$device.desktop ? 'p-3' : $LoginInterface.screens.login ? 'p-2' : 'p-1'} p-r flex-column {$LoginInterface.screens.register
			? 'register'
			: $LoginInterface.screens.kyc
				? 'kyc'
				: 'login'}"
		style="justify-content: safe center; "
	>
		<div class="logo_w z2 maxW100 d-flex flex-column ai-c jc-c {$device.desktop ? '' : 'pb-1'}">
			<img class="logo {$device.mobile ? 'mb-2' : 'mb-4'}" src={$themeData.darkMode ? `${contentTheme}/${$themeID}/logo-white.svg` : `${contentTheme}/${$themeID}/logo.svg`} alt="Logo" />
		</div>

		{#if $LoginInterface.screens.login || $LoginInterface.screens.invite}
			<div
				class="loginPage_i maxW100 z2 w100 d-flex flex-column ai-c jc-c"
				class:login-bottom-space={$LoginInterface.state !== eLoginStates.Login &&
					$LoginInterface.state !== eLoginStates.Enter2fa &&
					$LoginInterface.state !== eLoginStates.PasskeyCreateSuccessful &&
					$LoginInterface.state !== eLoginStates.PasskeyGet}
			>
				<!-- INVITE ENTRY -->
				{#if $LoginInterface.screens.invite}
					<LoginInvite />
				{/if}

				{#if $LoginInterface.state === eLoginStates.Waiting}
					<BBALoader forceVisible />
					<!-- <SpinLoader transparent /> -->
				{/if}

				<!-- LOGIN FORM -->
				{#if $LoginInterface.state === eLoginStates.Login}
					<LoginForm {core} {URL} />
				{/if}

				<!-- 2FA -->
				{#if $LoginInterface.state === eLoginStates.Enter2fa}
					<Enter2Fa {core} />
				{/if}
				{#if $LoginInterface.state === eLoginStates.Create2fa}
					<Create2Fa {core} />
				{/if}

				{#if $LoginInterface.state === eLoginStates.PasskeyOffer}
					<PasskeyOffer {core} />
				{/if}
				{#if $LoginInterface.state === eLoginStates.PasskeyCreateSuccessful}
					<PasskeyCreateSuccessful {core} />
				{/if}
				{#if $LoginInterface.state === eLoginStates.PasskeyGet}
					<PasskeyGet {core} />
				{/if}

				<!-- {#if $LoginInterface.state === eLoginStates.PasskeyCreate}
					<PasskeyCreate {core} />
				{/if} -->

				<!-- SELECT COMPANY -->
				{#if $LoginInterface.objects.companyList && $LoginInterface.state === eLoginStates.Customers && $accountInformation.cid === 0}
					<Company {core} />
				{/if}

				<!-- SECURITY QUESTIONS -->
				{#if $LoginInterface.state === eLoginStates.Questions}
					<Questions {core} />
				{/if}

				<!-- RESET PASSWORD -->
				{#if $LoginInterface.state === eLoginStates.Reset}
					<ResetPassword {core} />
				{/if}
				{#if $LoginInterface.state === eLoginStates.Recover}
					<RecoverPassword {core} />
				{/if}

				<!-- TEMP PASSWORD -->
				{#if $LoginInterface.state === eLoginStates.TempPassLink || $LoginInterface.state === eLoginStates.TempPassConfirm || $LoginInterface.state === eLoginStates.forceResetPassword}
					<TempPassword {core} />
				{/if}
			</div>
		{/if}
		{#if $LoginInterface.screens.register || $LoginInterface.screens.kyc}
			<div class="_fullpage maxW100 ai-c jc-c b-r d-flex z2 flex-column">
				<div class="_fullpage_r maxW100 b-r ss bg-blur {$device.desktop ? 'p-5' : 'p-4'} d-flex flex-1 flex-column ai-c jc-c">
					{#if $LoginInterface.screens.register}
						<Register
							on:reject={() => forceuserLogoff()}
							on:success={() => {
								location.replace('login');
							}}
						/>
					{/if}
					{#if $LoginInterface.screens.kyc}
						<KYC data={$LoginInterface.objects.loginObj} on:logout={() => forceuserLogoff()} on:complete={async () => await loginStateSwitch(eLoginStates.KycComplete)} />
					{/if}
				</div>
				{#if $LoginInterface.screens.register}
					<Button text={$LoginInterface.screens.kyc ? 'Skip KYC' : 'Cancel'} size="sm" kind="default round btn-w1" className="mt-3" onClick={() => handleCancel('register')} />
				{:else if $LoginInterface.screens.kyc}
					{#if $LoginInterface.state !== eLoginStates.KycComplete}
						<Button text={$LoginInterface.screens.kyc ? 'Skip KYC' : 'Cancel'} size="sm" kind="default round btn-w1" className="mt-3" onClick={() => handleCancel('kyc')} />
					{/if}
				{/if}
			</div>
		{/if}

		<Portal target={document.body}>
			<div class="altBg_w">
				<div id="altStyleBG" class="altStyle_bg z1" style="background-image:url('{isProduction ? `${contentTheme}/${$themeID}/altStyle-1.jpg` : `${contentTheme}/${$themeID}/altStyle-1.jpg`}');" />
			</div>
		</Portal>
	</main>
{/if}

<style>
	main {
		width: 100%;
		height: calc(var(--app-height) * 100);
		max-height: 100vh;
		max-height: 100dvh;
		max-height: calc(var(--app-height) * 100);
	}

	.loginPage_i {
		width: 100%;
	}

	.logo_w {
		width: 100%;
	}

	.altBg_w {
		max-height: 100%;
		height: 100%;
		width: 100%;
		z-index: 1;
		position: fixed;
		overflow: visible !important;
		user-select: none;
		pointer-events: none;
	}

	:global(.altBg_w:before) {
		content: '';
		position: fixed;
		z-index: 2;
		top: 0;
		left: 0;
		right: 0;
		background: rgb(255, 255, 255);
		background: linear-gradient(40deg, rgba(255, 255, 255, 0.55) -20%, rgba(229, 237, 255, 0.99) 55%, rgba(255, 255, 255, 0.45) 110%);
		width: 100%;
		height: 100%;
		min-width: 100dvw;

		min-height: 100dvh;
	}

	:global([data-theme='dark'] .altBg_w:before) {
		content: '';
		position: fixed;
		top: 0;
		left: 0;
		right: 0;
		bottom: 0;
		width: 100%;
		height: 100%;
		z-index: 2;
		background: rgb(0, 0, 0);
		background: linear-gradient(180deg, rgba(0, 0, 0, 0.875) 40%, rgb(0, 0, 0) 100%, rgb(0 0 0));
		opacity: 0.9;
	}

	.altStyle_bg {
		background: none;
		display: block;
		position: fixed;
		width: 100%;
		height: 100%;
		z-index: 0;
		top: 0;
		left: 0;
		right: 0;
		bottom: 0;
		background-size: cover;
		background-repeat: no-repeat;
		background-position: center center;
		animation: breath 115s linear infinite;
		-webkit-animation: breath 115s linear infinite;
	}

	.altStyle_bg::before {
		content: '';
		opacity: 0;
		transition: all 1.4s ease;
	}

	main.kyc .altStyle_bg,
	main.register .altStyle_bg {
		transition: all 0.3s ease;
		width: 100%;
		max-height: 100vh;
	}

	main.kyc .altStyle_bg:before,
	main.register .altStyle_bg:before {
		content: '';
		display: block;
		width: 100%;
		height: 100%;
		position: absolute;
		top: 0;
		left: 0;
		z-index: 5;
		opacity: 0.75;
	}
	:global(.loginNote) {
		display: block;
		text-align: center;
		padding: 10px 0;
		margin: 0;
		font-size: 13px;
		font-weight: 600;
	}

	/* .login-bottom-space {
		padding-bottom: 150px;
	} */

	:global(._login .bbInput input.error) {
		background-color: #fff0f0 !important;
	}

	._fullpage {
		width: 650px;
	}

	/* desktop only */
	@media only screen and (min-width: 992px) {
		.logo {
			max-width: 200px;
			max-height: 35px;
		}
	}

	/* mobile only and tablet */
	@media only screen and (max-width: 992px) {
		:global(html.non_pwa #loginMain) {
			padding-top: 30px !important;
			padding-bottom: 30px !important;
		}
		:global(html #loginMain) {
			padding-top: 60px !important;
			padding-bottom: 60px !important;
		}

		.altBg_w {
			user-select: none;
			pointer-events: none;
			z-index: -1;
			min-height: 100dvh !important;
			height: -webkit-fill-available !important;
		}

		:global(html.non_pwa .altBg_w) {
			z-index: 0 !important;
		}

		:global(.altBg_w:before) {
			background: rgb(255, 255, 255);
			background: linear-gradient(169deg, rgba(255, 255, 255, 1) 0%, rgba(229, 237, 255, 0.99) 15%, rgba(255, 255, 255, 0.45) 100%);
		}
		:global([data-theme='dark'] .altBg_w:before) {
			background: rgb(0, 0, 0);
			background: linear-gradient(169deg, rgba(0, 0, 0, 1) 0%, rgba(0, 0, 0, 0.99) 15%, rgba(0, 0, 0, 0.45) 100%);
		}

		.logo {
			max-width: 140px;
			max-height: 35px;
		}
		._fullpage {
			width: 100%;
		}
	}

	:global(.ctd) {
		/* instead l-t50 */
		top: 4.5px;
	}
</style>
