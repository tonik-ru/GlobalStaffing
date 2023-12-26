<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { accountInformation, themeID, route, themeData } from '$lib/services/utilities/stores';
	import { Button, Link, Input, Dropdown, Search, Label, Checkbox, SvgIcon, Countdown } from '$lib/services/elements';
	import { src, device, isSafe, isProduction, assets, contentTheme } from '$lib/services/utilities/general';
	import { getParam, removeURLQuery, getAllParams } from '$lib/services/utilities/urls';
	import { Regex } from '$lib/services/utilities/regex';
	import topPageLoader from '../loaders/topPageLoader';
	import Register from './Register.svelte';
	import KYC from './KYC.svelte';
	import { userLogoff, forceuserLogoff, Login, LoginInterface, loadState, handleInvite, RegisterInterface, loginStateSwitch } from './services';
	import { onMount } from 'svelte';
	import { scale } from 'svelte/transition';
	import { circOut } from 'svelte/easing';
	import { ModalCreate } from '../modals/modalHandler';
	import { goto } from '$app/navigation';
	import SpinLoader from '../loaders/SpinLoader.svelte';
	import { eLoginStates } from '$lib/services/misc/types';
	// import { bbaLoaderComponent } from '../loaders/BBALoader.svelte';

	export let URL = {} as {
		url: string;
		params: Record<string, string>;
	};

	// bbaLoaderComponent({ open: true });

	const core = new Login();
	const modalCreate = new ModalCreate();
	let showManual2FA = false;
	let companyFilter: any = undefined;
	let sessionExpired = false;

	/* REGISTER AND KYC CONDITIONS PASS */
	// let getURL = '';
	let pinprocess = false;
	let isMounted = false;
	onMount(async () => {
		topPageLoader({ open: true, lock: true });
		let proceed = await loadState({ params: URL.params, url: URL.url });

		if (proceed) {
			if (!$accountInformation) return;
			/* LOAD STATES */
			if ($accountInformation.loginStatus === 200) {
				const permission = URL?.params['permission'];
				if (permission === '0') {
					core.waitingUI();
					userLogoff({ auto: false, refresh: false });
					modalCreate.modalType = 'error';
					modalCreate.modalTitle = 'No Permissions To Access Account';
					modalCreate.modalOpen = true;
					modalCreate.create();
					loadState({ params: URL.params, url: URL.url });
					return;
				}
			}
			if (!$LoginInterface.screens.invite && !$LoginInterface.screens.kyc && !$LoginInterface.screens.register) {
				if ($accountInformation.loginStatus === 200 && $accountInformation.kycLevel == 0 && $accountInformation.systemState == 1) {
					// redirect back to dashboard if login state is 200
					core.waitingUI();
					goto('/');
					// location.replace('/');
				} else if ($accountInformation.loginStatus > 0 && $accountInformation.kycLevel == 0 && $accountInformation.systemState == 1) {
					// cases: customer switch
					core.waitingUI();
					core.userLogin();
				} else if (!$accountInformation.isLoggedIn && $accountInformation.loginStatus > 0 && $accountInformation.loginStatus < 200 && $accountInformation.uid && $accountInformation.systemState == 1) {
					// state in the middle
					core.waitingUI();
					core.userLogin();
				} else if ($accountInformation.kycLevel != 0) {
					// reopen KYC form if kyc level not 0
					//core.waitingUI();
					core.userLogin();
				} else if ($accountInformation.systemState == 2) {
					// todo: show error on the login page and login form
					core.waitingUI();
					alert('System Offline');
				} else {
					if ($accountInformation.customerState == 2) {
						core.waitingUI();
						alert('Account is locked/hold');
					}
				}
			}
		}

		/* HANDLE SESSION EXPIRED */
		const sessionexpired = URL?.params['sessionexpired'];
		if (sessionexpired === '1') {
			sessionExpired = true;
			removeURLQuery('sessionexpired');
		}

		isMounted = true;
		topPageLoader({ open: false });
	});

	const expirationLogin = () => {
		sessionExpired = false;
	};

	const handleCancel = async (state: string) => {
		await core.resetLoginScreen();
		if (state == 'kyc') {
			goto('/');
		} else if (state == 'register') {
			if (getParam('invite')) {
				let inviteKey = getParam('invite') || '';
				// goto('/login', { invite: inviteKey });
				goto(`/login?`);
			} else {
				goto('/login');
			}
		}
	};

	const customerPin = async (a: any, b: any, c: any) => {
		pinprocess = true;
		await core.customerPin(a, b, c);
		setTimeout(() => {
			pinprocess = false;
		}, 500);
	};

	const browserClipboardReadSupport = navigator && navigator.clipboard && navigator.clipboard.read !== undefined ? true : false;
	const autoClipboardFAGrab = async () => {
		if ($LoginInterface.state === eLoginStates.Enter2fa) {
			const clipboardContents = await navigator.clipboard.readText();
			if (clipboardContents && clipboardContents.length === 6) {
				core.user2FACode = clipboardContents;
			}
		}
	};

	$: pageAlignment = 'jc-c';
	$: if ($device.desktop) {
		pageAlignment = 'jc-c';
	} else {
		if ($LoginInterface.screens.login) {
			if ($LoginInterface.state === eLoginStates.Customers || $LoginInterface.state === eLoginStates.Create2fa || $LoginInterface.state === eLoginStates.Questions) {
				pageAlignment = 'jc-s';
			}
		} else if ($LoginInterface.screens.register) {
			if ($RegisterInterface.states.terms) {
				pageAlignment = 'jc-c';
			} else {
				pageAlignment = 'jc-s';
			}
		} else if ($LoginInterface.screens.kyc) {
			pageAlignment = 'jc-s';
		} else {
			pageAlignment = 'jc-c';
		}
	}
</script>

<!-- ##################### -->
<!-- {JSON.stringify($LoginInterface)} -->
{#if isMounted}
	FFFFFFFFFFFFFF
	{$LoginInterface.state}
	<main
		class="d-flex ns {pageAlignment} ai-c z2 {$device.desktop ? 'p-3' : $LoginInterface.screens.login ? 'p-2' : 'p-1'} p-r flex-column {$LoginInterface.screens.register
			? 'register'
			: $LoginInterface.screens.kyc
			? 'kyc'
			: 'login'}"
	>
		<div class="logo_w z2 maxW100 d-flex flex-column ai-c jc-c {$device.desktop ? '' : 'p-3'}">
			<!-- {$accountInformation.uid}
			{$accountInformation.cid} -->
			<img class="logo {$device.mobile ? 'my-2' : 'my-4'}" src={$themeData.darkMode ? `${contentTheme}/${$themeID}/logo-white.svg` : `${contentTheme}/${$themeID}/logo.svg`} alt="Logo" />
		</div>

		{#if $LoginInterface.screens.login || $LoginInterface.screens.invite}
			<div class="loginPage_i maxW100 z2 w100 d-flex flex-column ai-c jc-c">
				<!-- INVITE ENTRY -->
				{#if $LoginInterface.screens.invite}
					<div in:scale={{ duration: 300, start: 0.8, opacity: 1, easing: circOut }} class="_invite d-flex flex-column ac-c ai-c w100 shadow-normal">
						<div class="bg-white w100 b-r p-4 ss">
							<SvgIcon icon="app/cactus.svg" size={80} className="AlignCenter mb-2" />
							<span class="db w100 fs120 t-6 text-center mb-2">Invitation</span>
							<span class="db text-center mb-4">
								You have been invited to access a customer account. Accept the invitation by either logging in with your existing account or register a new user account.
							</span>
							<hr class="mt-2 dt w100 fl cb" />
							<div class="row my-3 w100">
								<div class="col-12 col-md-6">
									<span class="AlignCenter fs110 t-6 mt-3">Existing Users</span>
									<span class="AlignCenter fs80 t-4 mb-3 mt-1 text-center">You will be able to select a customer account during login.</span>
									<Button text={_.GetLabel('login')} kind="primary" size="lg" className="w100 mb-2" onClick={() => handleInvite('login')} />
								</div>
								<div class="col-12 col-md-6">
									<span class="AlignCenter fs110 t-6 mt-3">New Users</span>
									<span class="AlignCenter fs80 t-4 mb-3 mt-1 text-center">New user will linked to invitation sending customer account.</span>
									<Button text={_.GetLabel('register')} kind="primary" size="lg" className="w100 mb-2" onClick={() => handleInvite('register')} />
								</div>
							</div>
						</div>
						<Link text={_.GetLabel('cancel')} kind="white" className="loginNote AlignCenter" onClick={() => forceuserLogoff()} />
					</div>
				{/if}

				<!-- LOGIN FORM -->
				{#if $LoginInterface.state === eLoginStates.Login && !$LoginInterface.objects.loginObj}
					<div class="_login d-flex flex-column ac-c ai-c w100">
						<!-- SESSION EXPIRED MESSAGE -->
						{#if sessionExpired}
							<div class="bg-white w100 b-r p-4 mb-3 ss">
								<SvgIcon icon="app/cactus.svg" size={80} className="AlignCenter mb-2" />
								<span class="db w100 fs120 t-6 text-center mb-2">Session expired</span>
								<span class="db text-center mb-3">Your session has expired due to inactivity.</span>
								<Button text={_.GetLabel('login')} kind="primary" size="xl" className="w100" onClick={expirationLogin} />
							</div>
						{:else}
							<!-- NORMAL LOGIN SCREEN -->
							{#if !$accountInformation.isLoggedIn}
								<div class="w100">
									<Input
										required="silent"
										rejectPattern={Regex.Email()}
										on:rejectPattern={() => core.loginUserNameIsEmailError()}
										placeholder="Username"
										componentClass="bbl0 bbr0"
										bind:value={core.user}
										size="xl"
										autoFocus
									/>
									<Input
										required="ignorePattern"
										hideErrorMessage
										type="password"
										placeholder="Password"
										componentClass="btl0 btr0"
										bind:value={core.pass}
										size="xl"
										on:enterKey={() => (core.pass ? core.userLogin() : undefined)}
									/>
									<p class="loginNote">Never share your login credentials with anyone else.</p>
									<Button text={_.GetLabel('login')} validate="_login" kind="primary" size="xl" className="w100" on:submit={() => core.userLogin()} />
								</div>

								{#if $route.params.invite}
									<Link
										text="Cancel Invite"
										className="loginNote p-0 mt-2"
										kind="white"
										onClick={() => {
											goto('/login');
										}}
									/>
								{/if}

								<Link
									text="Forgot Password ?"
									className="loginNote"
									kind="white"
									onClick={() => {
										loginStateSwitch(eLoginStates.Reset);
									}}
								/>
							{:else}
								<Button text="Logoff" kind="primary" size="lg" className="w100" onClick={() => forceuserLogoff()} />
								<!-- <Button text="Switch" kind="primary" size="lg" className="w100" onClick={switchUser} /> -->
							{/if}
						{/if}
					</div>
				{/if}

				<!-- 2FA -->
				{#if $LoginInterface.objects.loginObj && $LoginInterface.state === eLoginStates.Enter2fa}
					<div class="_2fa d-flex flex-column ac-c ai-c w100 bg-white b-r shadow-normal">
						<h5 class="db p30 text-center mb-0">Two-Factor Authentication</h5>
						<hr class="w100 m0 p0" />
						<div class="w100 p30">
							<h6 class="AlignCenter">Enter Your Token</h6>
							<p class="db fs90 text-center">Enter the six-digit token that the app generated for you.</p>
							<div class="_2faTokenB AlignCenter dt">
								<div class="d-flex jc-c mb-3 ai-stretch">
									<div class="p-r d-flex w60 flex-1">
										<Input
											type="search"
											inputmode="numeric"
											selectAll
											autocomplete="off"
											placeholder="Your Token"
											size="xl"
											bind:value={core.user2FACode}
											autoFocus
											className="flex-1"
											componentClass="{browserClipboardReadSupport ? 'btr0 bbr0' : ''} text-center fs130"
											required="silent"
											minLength="6"
											maxLength="6"
											preventPattern={Regex.twoFa()}
											rejectPattern={Regex.twoFa()}
											on:enterKey={() => core.submit2FA()}
										/>
										<Countdown
											isClock
											restartOnReachEnd
											devideFactor={2}
											pulse={4}
											pause={$LoginInterface.ui.pause2FACountDown}
											timeBasedClass={{ timeleft: 3, class: 'danger' }}
											tiny
											reverse
											style="width:25px;"
											className="p-a l-r p-2 m-0 text-muted-light ctd"
											on:done={() => (core.user2FACode = '')}
										/>
									</div>
									{#if browserClipboardReadSupport}
										<Button size="xl" className="btl0 bbl0" icon="clipboard" kind="default" onClick={autoClipboardFAGrab} data-tip="Paste from clipboard" />
									{/if}
								</div>
								<div class="d-flex ai-c jc-c">
									<Checkbox text="Remember this device" bind:checked={core.rememberDevice} />
								</div>
								<Button text="Confirm" size="xl" className="w100 mt-3" onClick={() => core.submit2FA()} />
							</div>
							<span class="bbLink fs75 t-6 text-muted dib text-center AlignCenter mt-3" on:click={() => core.sendPasskey()}>Login Using Passkey</span>
						</div>
					</div>
					<Link text="Cancel" className="loginNote AlignCenter mt-1" kind="white" onClick={() => forceuserLogoff()} />
				{/if}
				{#if $LoginInterface.objects.loginObj && $LoginInterface.state === eLoginStates.Create2fa}
					<div class="_2faCreate d-flex flex-column ac-c ai-c w100 bg-white b-r shadow-normal">
						<div class="w100 p30 text-center">
							<h5 class="db text-center mb-3">Two-Factor Authentication</h5>
							<p class="fs90 mb-0 text-center maxW70 AlignCenter mmaxW100">
								Your accounts needs a 2FA protection in order to login. Please scan the QR code generated, or enter key manually into your Google Authenticator application.
							</p>
						</div>
						<hr class="w100 m0 p0" />
						<div class="w100 p30">
							<div class="row g-3">
								<div class="col-12 col-md-4 text-center">
									<Label text="Step 1" className="mb-1 AlignCenter" />
									<h6 class="db w100 mb-3">Get the Authenticator App</h6>

									<img class="w75 mb-4" src="{assets}/content/images/google-auth.png" alt="Google Authenticator Logo" />

									<div class="dt wa AlignCenter">
										<Link className="fl cl me-1" href="https://apps.apple.com/us/app/google-authenticator/id388497605" target="_new">
											<img width="80" src="{assets}/content/images/apple-store.svg" alt="Google Authenticator App - Apple Store" />
										</Link>
										<Link className="fl cr" href="https://play.google.com/store/apps/details?id=com.google.android.apps.authenticator2&hl=sl&gl=US" target="_new">
											<img width="90" src="{assets}/content/images/googe-play.svg" alt="Google Authenticator App - Google Play" />
										</Link>
									</div>
								</div>
								<div class="col-12 col-md-4 text-center">
									<Label text="Step 2" className="mb-1 AlignCenter" />
									<h6 class="db w100">Scan this QR code</h6>
									{#if isSafe(() => $LoginInterface.objects.loginObj.data.url)}
										<img class="w80 AlignCenter" src={$LoginInterface.objects.loginObj.data.url} alt="Authenticator QR Code" />
									{/if}

									{#if showManual2FA}
										<span class="fs100 mt-1 mb-2 db t-6">Enter the code manually</span>
										<div class="d-flex gap-2 ai-c jc-c">
											<!-- <Input value={$LoginInterface.objects.loginObj.data.entryKey} componentClass="round text-center t-6" selectAll readOnly /> -->
											<span class="t-6 fs80 nowrap">{$LoginInterface.objects.loginObj.data.entryKey}</span>
											<Button icon="clipboard" size="sm" kind="default" clipboard={$LoginInterface.objects.loginObj.data.entryKey} />
										</div>
									{:else}
										<Link text="Can't scan?" className="AlignCenter dib" onClick={() => (showManual2FA = true)} />
									{/if}
								</div>
								<div class="_2faEnterNew col-12 col-md-4 text-center">
									<Label text="Step 3" className="mb-1 AlignCenter" />
									<h6 class="db w100">Set up Authenticator</h6>
									<p class="mb-4 db">Enter the six-digit token that the app generated for you.</p>
									<Input size="xl" required componentClass="text-center" className="mb-2" placeholder="Token" bind:value={core.user2FACode} on:enterKey={() => core.submit2FA()} />
									<Button text="Confirm" size="xl" className="w100" validate="_2faEnterNew" onClick={() => core.submit2FA()} />
								</div>
							</div>
						</div>
					</div>
					<Link text={_.GetLabel('cancel')} kind="white" className="loginNote AlignCenter" onClick={() => forceuserLogoff()} />
				{/if}

				<!-- SELECT COMPANY -->
				{#if $LoginInterface.objects.loginObj && $LoginInterface.objects.companyList && $LoginInterface.state === eLoginStates.Customers && $accountInformation.cid === 0}
					<div in:scale={{ duration: 300, start: 0.8, opacity: 1, easing: circOut }} class="_company d-flex flex-column ac-c ai-c w100 bg-blur b-r shadow-normal">
						<div class="c_head w100 p20 bg-blur d-flex flex-column ai-c jc-c b-r ss z10">
							<h6 class="mb0">Choose a Customer</h6>
							<div class="d-flex gap-2 mt-3 w100">
								<!-- {#if $LoginInterface.objects.companyList.groups.length > 0}
									<Dropdown placeholder="Filter" className="flex-1" forceDefault={[{ text: 'All', value: '' }]} items={$LoginInterface.objects.companyList.groups} bind:selectedValue={companyFilter} />
								{/if} -->
								<Search element="companyList" size="lg" className="w100" child="company_btn" />
							</div>
						</div>
						<div id="companyList" class="companyList w100 p20 shadow-normal">
							{#if $LoginInterface.objects.companyList['pinned'].length > 0}
								<ul>
									{#each $LoginInterface.objects.companyList['pinned'] as company, i}
										{#if !companyFilter || (companyFilter && companyFilter == company['tag'])}
											<li>
												<div class="br mb-2 p-r company_btn" on:click|preventDefault={() => core.selectCustomer(company['id'])} on:keyup>
													<div class="w100 db company_btn_i d-flex flex-column jc-c ai-c">
														<Link
															icon="pin-unset"
															className="text-muted p-a l0 l-l c_pin pin-unset active d-flex jc-c ai-c"
															iconSize="xs"
															onClick={() => (!pinprocess ? customerPin(false, i, company['id']) : void 0)}
														/>
														{#if !pinprocess}
															<span class="tag db t-6 fs80 text-muted w100">{company['tag'] ? company['tag'] : ''}</span>
															<span class="name db t-6 w100 text-muted">{company['name']}</span>
														{:else}
															<SpinLoader delay={false} className="AlignCenter my-2" />
														{/if}
													</div>
												</div>
											</li>
										{/if}
									{/each}
								</ul>
							{/if}
							{#if $LoginInterface.objects.companyList['pinned'].length > 0 && $LoginInterface.objects.companyList['notpinned'].length > 0}
								<br />
							{/if}
							{#if $LoginInterface.objects.companyList['notpinned'].length > 0}
								<ul>
									{#each $LoginInterface.objects.companyList['notpinned'] as company, i}
										{#if !companyFilter || (companyFilter && companyFilter == company['tag'])}
											<li>
												<div class="br mb-2 p-r company_btn" on:click|preventDefault={() => core.selectCustomer(company['id'])} on:keyup>
													<div class="w100 db company_btn_i d-flex flex-column jc-c ai-c">
														<Link icon="pin-set" className="text-muted p-a l0 l-l c_pin" iconSize="sm" onClick={() => (!pinprocess ? customerPin(true, i, company['id']) : void 0)} />
														{#if !pinprocess}
															<span class="tag db t-6 fs80 text-muted w100">{company['tag']}</span>
															<span class="name db t-6 w100 text-muted">{company['name']}</span>
														{:else}
															<SpinLoader delay={false} className="AlignCenter my-2" />
														{/if}
													</div>
												</div>
											</li>
										{/if}
									{/each}
								</ul>
							{/if}
						</div>
						<div class="w100 p20">
							<Button text="Logoff" kind="default" className="btn-w1 AlignCenter" onClick={() => forceuserLogoff()} />
						</div>
					</div>
				{/if}

				<!-- SECURITY QUESTIONS -->
				{#if $LoginInterface.objects.loginObj && $LoginInterface.state === eLoginStates.Questions}
					<div class="_secQ d-flex flex-column ac-c ai-c w100 bg-white b-r shadow-normal">
						<div class="w100 p30 text-center">
							<h5 class="db text-center mb-2">Set Security Questions</h5>
							<p class="fs90 mb-0">Providing security questions and answers is required. You will need to enter them for high-risk system operations, like exporting wallet keys.</p>
						</div>
						<hr class="w100 m0 p0" />
						{#if $LoginInterface.objects.loginObj['data']}
							<div class="w100 p30">
								<Dropdown
									required
									label="Security Question 1"
									placeholder="Security Question 1"
									className="mb-2"
									items={$LoginInterface.objects.loginObj['data'][1]}
									itemsConstructor="text:Value,value:ID"
									bind:selectedValue={core.q1}
								/>
								<Input required label="Security Answer 1" placeholder="Answer 1" className="mb-4" bind:value={core.a1} />

								<Dropdown
									required
									label="Security Question 2"
									placeholder="Security Question 2"
									className="mb-2"
									items={$LoginInterface.objects.loginObj['data'][2]}
									itemsConstructor="text:Value,value:ID"
									bind:selectedValue={core.q2}
								/>
								<Input required label="Security Answer 2" placeholder="Answer 2" className="mb-4" bind:value={core.a2} />

								<Dropdown
									required
									label="Security Question 3"
									placeholder="Security Question 3"
									className="mb-2"
									items={$LoginInterface.objects.loginObj['data'][3]}
									itemsConstructor="text:Value,value:ID"
									bind:selectedValue={core.q3}
								/>
								<Input required label="Security Answer 3" placeholder="Answer 3" className="mb-4" bind:value={core.a3} />

								<Button text="Continue" size="lg" className="w100" validate="_secQ" onClick={() => core.submitSecQ()} />
							</div>
						{:else}
							<SpinLoader delay={false} className="AlignCenter my-3" />
						{/if}
					</div>
					<Link text="Cancel" className="loginNote AlignCenter mt-1" kind="white" onClick={() => core.cancelLogin()} />
				{/if}

				<!-- RESET PASSWORD -->
				{#if $LoginInterface.state === eLoginStates.Reset}
					<div class="_resetPass d-flex flex-column ac-c ai-c w100 bg-white b-r shadow-normal">
						<div class="w100 p30 text-center">
							<h5 class="db text-center mb-2">{_.GetLabel('Recover Your Password')}</h5>
							<p class="fs90 mb-0">{_.GetHelp('recoverPass')}</p>
						</div>
						<hr class="w100 m0 p0" />
						<div class="w100 p30">
							<Input
								required
								label="Email Address"
								type="email"
								size="xl"
								placeholder="Your Email Address"
								className="mb-4"
								bind:value={core.resetPassEmail}
								on:enterKey={() => core.requestPassResetCode()}
							/>
							<Button text="Recover" size="lg" className="w100" validate="_resetPass" onClick={() => core.requestPassResetCode()} />
						</div>
					</div>
					<Link text="Cancel" className="loginNote AlignCenter mt-1" kind="white" onClick={() => core.cancelLogin()} />
				{/if}
				{#if $LoginInterface.state === eLoginStates.Recover}
					<div class="_resetPass d-flex flex-column ac-c ai-c w100 bg-white b-r shadow-normal">
						<div class="w100 p30 text-center">
							<h5 class="db text-center mb-0">Set a New Password</h5>
						</div>
						<hr class="w100 m0 p0" />
						<div class="w100 p30">
							<Input required label="New Password" type="password" size="xl" className="mb-4" bind:value={core.pass} />
							<Input required label="Confirm Password" type="password" size="xl" className="mb-4" on:enterKey={() => core.submitNewPassword()} />
							<Button text="Set New Password" size="lg" className="w100" validate="_resetPass" onClick={() => core.submitNewPassword()} />
						</div>
					</div>
					<Link text="Cancel" className="loginNote AlignCenter mt-1" kind="white" onClick={() => core.cancelLogin()} />
				{/if}

				<!-- TEMP PASSWORD -->
				{#if $LoginInterface.state === eLoginStates.TempPassLink || $LoginInterface.state === eLoginStates.TempPassConfirm}
					<div in:scale={{ duration: 400, start: 0.8, opacity: 1, easing: circOut }} class="_resetPass d-flex flex-column ac-c ai-c w100 bg-white b-r shadow-normal">
						{#if $LoginInterface.state !== eLoginStates.TempPassConfirm}
							<div class="w100">
								<div class="w100 p30 text-center">
									<h5 class="db text-center mb-0">Set a New Password</h5>
								</div>
								<hr class="w100 m0 p0" />
								<div class="w100 p30">
									<Input required label="New Password" type="password" size="xl" className="mb-4" bind:value={core.tempPass} />
									<Input required label="Confirm Password" type="password-confirm" size="xl" className="mb-4" on:enterKey={() => core.submitNewPassword()} />
									<Button text="Set New Password" size="lg" className="w100" validate="_resetPass" onClick={() => core.tempPassSubmitNew(false)} />
								</div>
							</div>
						{:else}
							<div in:scale={{ duration: 300, start: 0.8, opacity: 1, easing: circOut }} class="w100 text-center">
								<div class="w100 p30">
									<h5 class="db text-center mb-0">Confirm SMS Code</h5>
								</div>
								<hr class="w100 m0 p0" />
								<div class="w100 p30">
									<Input required placeholder="SMS Code" type="number" size="xl" className="mb-4" bind:value={core.authentication.sms} />
									<Button text="Confirm New Password" size="lg" className="w100" validate="_resetPass" onClick={() => core.tempPassSubmitNew(true)} />
								</div>
							</div>
						{/if}
					</div>
					<Link text="Cancel" className="loginNote AlignCenter mt-1" kind="white" onClick={() => core.cancelLogin()} />
				{/if}
			</div>
		{/if}
		{#if $LoginInterface.screens.register || $LoginInterface.screens.kyc}
			<div class="_fullpage maxW100 ai-c jc-c b-r d-flex z2">
				<div class="_fullpage_r maxW100 b-r shadow-menu bg-white {$device.desktop ? 'p-5' : 'p-4'} d-flex flex-1 flex-column ai-c jc-c">
					{#if $LoginInterface.screens.register}
						<Register
							on:reject={() => forceuserLogoff()}
							on:success={() => {
								location.replace('login');
								// loginState('login');
								// loginScreen('login');
							}}
						/>
						<Button text={$LoginInterface.screens.kyc ? 'Skip KYC' : 'Cancel'} kind="default round btn-w1" className="mt-2" onClick={() => handleCancel('register')} />
					{/if}
					{#if $LoginInterface.screens.kyc}
						<KYC data={$LoginInterface.objects.loginObj} on:logout={() => forceuserLogoff()} on:complete={() => loginStateSwitch(eLoginStates.KycComplete)} />
						{#if $LoginInterface.state !== eLoginStates.KycComplete}
							<Button text={$LoginInterface.screens.kyc ? 'Skip KYC' : 'Cancel'} kind="default round btn-w1" className="mt-2" onClick={() => handleCancel('kyc')} />
						{/if}
					{/if}
				</div>
			</div>
		{/if}

		<div class="altBg_w">
			<div id="altStyleBG" class="altStyle_bg z1" style="background-image:url('{isProduction ? `${contentTheme}/${$themeID}/altStyle-1.jpg` : `${contentTheme}/${$themeID}/altStyle-1.jpg`}');" />
		</div>
	</main>
{/if}

<style>
	main {
		width: 100vw;
		min-height: 100vh;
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
		overflow: hidden !important;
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
		color: white !important;
		text-align: center;
		padding: 10px 0;
		margin: 0;
		font-size: 13px;
		font-weight: 600;
		text-shadow: 1px 2px 5px rgb(0 0 0 / 60%);
	}

	._login {
		max-width: 400px;
	}
	._invite {
		max-width: 600px;
	}
	:global(._login .bbInput input.error) {
		background-color: #fff0f0 !important;
	}

	._company {
		max-width: 500px;
	}
	.companyList {
		max-height: 50vh;
		overflow-x: hidden;
		overflow-y: auto;
		-webkit-overflow-scrolling: touch;
		overscroll-behavior: contain !important;
		overscroll-behavior-block: contain !important;
	}
	.companyList ul {
		list-style: none;
		padding: 0;
		margin: 0;
	}
	.companyList ul li > div {
		background: var(--bg-white);
		border-radius: 5px;
		box-shadow: 0 5px 13px -10px rgb(23 50 109 / 19%);
		cursor: pointer;
		display: block;
		margin: 0;
		padding: 6px 12px;
		text-align: center;
		width: 100%;
		opacity: 0.8;
	}
	.companyList ul li > div:hover {
		background: var(--bg-white);
	}
	.company_btn_i {
		height: 34px;
	}
	:global(.c_pin.pin-unset) {
		width: 32px;
		height: 32px;
		margin-left: 18px;
	}
	._2fa {
		max-width: 500px;
	}
	._2faCreate {
		max-width: 860px;
	}
	._2faTokenB {
		max-width: 310px;
		width: 310px;
	}
	:global(._2faTokenB button) {
		min-width: 100px;
	}

	._secQ {
		max-width: 500px;
	}

	._resetPass {
		max-width: 500px;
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
	@media only screen and (max-width: 991px) {
		/* main {
			overflow: hidden;
		} */
		.logo {
			max-width: 140px;
			max-height: 35px;
		}
		._fullpage {
			width: 100%;
		}

		._2faTokenB {
			width: 80vw;
		}
	}

	:global(.ctd) {
		/* instead l-t50 */
		top: 4.5px;
	}
</style>
