<script lang="ts">
	import _ from '../../services/utilities/languages';
	import Data from './../../services/utilities/data'
	import fetch from '../../services/utilities/fetch'
	import {src} from '../../services/utilities/general'
	import {Button, Link, Input, Dropdown, Search,Label, Checkbox} from './../../services/elements'
	import {collectFingerprint} from './../../services/utilities/fingerprint';
	import { createEventDispatcher } from 'svelte';
	import Register from './Register.svelte'
	import KYC from './KYC.svelte'
	import Storage from '../../services/utilities/storage'
	import fullPageLoader from '../../components/loaders/FullpageLoader';
	import {userLogoff} from './services'

	/*
	Public Enum eLoginStatus As Integer
		None = 0
		Success = 200
		needLAD = 1
		need2fa = 20
		passReset = 30
		missingQuestions = 35
		chooseCustomer = 38
		needKYC = 42
	End Enum
	*/
	//there is /usersLogin and /usersLogoff
	
	/*
	
	Public Class LoginInput
		Public Property userid As String
		Public Property pass As String
		Public Property captcha As String
		Public Property inviteData As String
		Public Property fingerprint As String
		Public Property lad As String
		Public Property lauc As String
		Public Property lld As String
	End Class

	*/

	const dispatch = createEventDispatcher();

	/* REGISTER AND KYC CONDITIONS PASS */
	let registerQuery = "";
	if (window) registerQuery = window.location.search;

	let modalOpen = false;
	let modalProps = [];
	let modalComponent;
	let modalData = [];

	const settings = new Data().get("sessionSettings");
	const storage = new Storage();
	
	let themeID = settings["theme"];

	/* set initial mode */
	let loginProcess = true;
	let registerProcess = false;
	let newPassword = false;
	let passResetCode;

	if (registerQuery.indexOf("invite=") > -1 || registerQuery.indexOf("register=") > -1) {
		loginProcess = false;
		registerProcess = true;
	}
	if (registerQuery.indexOf("reset=") > -1) {
		registerProcess = false;
		loginProcess = true;
		passResetCode = registerQuery.split("reset=")[1];
		newPassword = true;
	}


	let login = true;
	let user;
	let pass;
	let fp;
	let loginObj;
	
	let companyList;
	let companyFilter;

	let ask2FA = false;
	let create2FA = false;
	let two2faCode;
	let showManual2FA = false;

	let askQuestions = false;
	let q1,q2,q3,a1,a2,a3;

	let lad;
	let lld;
	let lauc;

	let resetPass = false;
	let resetPassEmail;

	let rememberDevice = false;

	let passObj = {};

	let kyc = false;
	let kycComplete = false;

	const userLogin = async (object?) => {
		if (object) {
			passObj = object;
		}
		if (user && pass) {
			passObj["userid"] = user;
			passObj["pass"] = pass;
		}
		if (!passObj["fingerprint"] && collectFingerprint()) {
			fp = collectFingerprint();
			passObj["fingerprint"] = fp;
		}

		// pass lad if exists in storage and is login process
		if (loginProcess && (storage.getCookie("lad") || lad)) {
			passObj["lad"] = lad ? lad : storage.getCookie("lad");
		}
		if (loginProcess && (storage.getCookie("lld") || lld)) {
			passObj["lld"] = lld ? lld : storage.getCookie("lld");
		}
		if (loginProcess && (storage.getCookie("lauc") || lauc)) {
			passObj["lauc"] = lauc ? lauc : storage.getCookie("lauc");
		}
		
		const res = await fetch.POSTJSON("usersLogin", passObj);
		
		if (res.ok) {
			loginObj = await res.json();
			if (loginObj["captcha"] == true) {
				fullPageLoader()
				import('recaptcha-v3')
				.then(module => {
					module.load("6LcQeAgdAAAAALHRCmR1becUnCYrF33vBtysrnNr").then((recaptcha) => {
						recaptcha.execute('submit').then((token) => {
							loginObj["captcha"] = token;
							fullPageLoader(false)
							console.log("captcha token" + token)
						});
					});
				});
			}

			// pass lad if received from server response, if no lad, remove it from cookies
			if (loginObj["lad"]) {
				lad = loginObj["lad"]
			} else {
				storage.deleteCookie("lad");
			}
			if (!passObj["lauc"] && loginObj["lauc"]) {
				lauc = loginObj["lauc"]
			}
			if (!passObj["lld"] && loginObj["lld"]) {
				lld = loginObj["lld"]
			}

			// COMPANY LIST
			if (loginObj.status == 38) {
				resetView();
				companyList = loginObj.data;
			}

			// 2FA
			if (loginObj.status == 20) {
				resetView();
				if (loginObj.data && loginObj.data.entryKey) { // add this when done testin:  && !loginObj.data.exists
					create2FA = true;
				} else {
					ask2FA = true;
				}
			}

			// SECURITY QUESTIONS
			if (loginObj.status == 35) {
				resetView();
				askQuestions = true;
			}

			// RESET PASSWORD
			if (loginObj.status == 30) {
				switchMode("recover")
			}

			// KYC NEEDED
			if (loginObj.status == 42) {
				resetView();
				switchMode("kyc");
				return;
			}

			// LOGIN SUCCESSFUL
			if (loginObj.status == 200) {
				if (loginObj["lauc"]) {
					storage.setCookie("lauc", loginObj["lauc"], 1);
				}
				if (loginObj["lld"]) {
					storage.setCookie("lld", loginObj["lld"], 180);
				}
				if (rememberDevice && loginObj["lad"]) {
					storage.setCookie("lad", loginObj["lad"], 30);
				}
				if (window.location.pathname.toLowerCase().startsWith("/login")) {
					fullPageLoader();
					setTimeout(() => {
						window.location.href = loginObj.waitingURL;
					}, 200);
				} else {
					dispatch("success");
				}
			}
		} else {
			modalData = await res.json();

			// handle password reset code sent to user // else show error normally
			if (modalData && modalData["errors"] && modalData["errors"][0] && modalData["errors"][0].ID == "info" &&  modalData["errors"][0].Value == 'Password Required') {
				import('../modals/Success.svelte').then(res => {
					modalComponent = res.default;
					modalProps["title"] = "Password Reset Code Sent";
					modalProps["text"] = "We have sent you a reset password code into your inbox. Use it to set a new password.";
					modalOpen = true;
				});
			} else {
				import('../modals/Error.svelte').then(res => {
					modalComponent = res.default;
					modalOpen = true;
				});
			}
		}
	}

	const resetView = async () => {
		ask2FA = false;
		create2FA = false;
		askQuestions = false;
	}
	
	const switchMode = (mode) => {
		if (mode == "login") {
			registerProcess = false;
			kyc = false;
			loginProcess = true;
		} else if (mode == "register") {
			loginProcess = false;
			kyc = false;
			registerProcess = true;
		} else if (mode == "kyc") {
			loginProcess = false;
			registerProcess = false;
			kyc = true;
		} else if (mode == "recover") {
			login = false;
			registerProcess = false;
			kyc = false;
			resetPass = true;
		}
	}

	// const userLogoff = async () => {
	// 	passObj["lauc"] = storage.getCookie("lauc");
	// 	passObj["lld"] = storage.getCookie("lld");
	// 	const response = await fetch.POSTJSON("usersLogoff", passObj);
	// 	storage.deleteCookie("lauc");
	// 	loginObj = undefined;
	// 	location.reload();
	// }

	const submit2FA = async () => {
		passObj["twoFA"] = two2faCode;
		await userLogin(passObj);
		delete passObj["twoFA"];
	}

	const selectCustomer = async (id) => {
		passObj["customerID"] = id;
		userLogin(passObj);
	}

	const companyPin = async (pin,item,id) => {
		event.preventDefault();
		event.stopPropagation();
		let cList = companyList;
		if (pin) {
			cList["pinned"].push(cList["notpinned"][item]);
			cList["notpinned"].splice(item, 1);
			cList["pinned"].sort(function(a, b){
				if(a.name < b.name) { return -1; }
				if(a.name > b.name) { return 1; }
				return 0;
			});
		} else {
			cList["notpinned"].push(cList["pinned"][item]);
			cList["pinned"].splice(item, 1);
			cList["notpinned"].sort(function(a, b){
				if(a.name < b.name) { return -1; }
				if(a.name > b.name) { return 1; }
				return 0;
			});
		}
		const savePin = await fetch.POSTJSON("saveCustomerPin", {id:id, pinned:pin}); 
		companyList = cList;

	}

	const submitSecQ = async () => {
		passObj["q1"] = q1;
		passObj["q2"] = q2;
		passObj["q3"] = q3;
		passObj["a1"] = a1;
		passObj["a2"] = a2;
		passObj["a3"] = a3;
		await userLogin(passObj);
		delete passObj["q1"], passObj["q2"], passObj["q3"], passObj["a1"], passObj["a2"], passObj["a3"];
	}

	const requestPassResetCode = async () => {
		passObj["emailAddress"] = resetPassEmail;
		fullPageLoader();
		import('recaptcha-v3')
		.then(module => {
			module.load("6LcQeAgdAAAAALHRCmR1becUnCYrF33vBtysrnNr").then((recaptcha) => {
				recaptcha.execute('submit').then((token) => {
					fullPageLoader(false);
					passObj["captcha"] = token;
					userLogin(passObj);
				});
			});
		});
	}
	const submitNewPassword = () => {
		passObj["passr"] = passResetCode;
		passObj["passn"] = pass;
		userLogin(passObj);
	}

	

	/* LOAD STATES */
	
	// login only if firstName exists in sessionSettings // means user is logged in already
	if (settings["firstName"] && !settings["customerName"]) {
		userLogin();
	}

	// redirect back to default if login state is 200px
	if (settings["firstName"] && settings["customerName"] && settings["kycLevel"] == 0) {
		location.replace("/")
	}

	// reopen KYC form if kyc level not 0
	if (settings["firstName"] && settings["customerName"] && settings["kycLevel"] != 0) {
		userLogin();
	}


</script>

<!-- ##################### -->


<main class="d-flex justify-content-center i-vc z2 p-2 p-md-0 p-r flex-{loginProcess ? "column" : "row"} {loginProcess ? "login" : (registerProcess ? "register" : "kyc")}" style="min-height:100vh">
	<div class="logo_w z2 d-flex flex-column align-items-center justify-content-center">
		<img class="logo {loginProcess ? "mb-3" : ""}" src="{src}/ContentTheme/{themeID}/logo-alt.png" alt="BBA Logo">
	</div>
	{#if loginProcess}
		<div class="loginPage_i z2 w100 d-flex flex-column align-items-center justify-content-center">
			<!-- LOGIN FORM -->
			{#if login && !loginObj && !newPassword}
				<div class="_login d-flex flex-column align-content-center align-items-center w100 shadow-normal">
					{#if !settings["isLoggedIn"]}
						<div class="w100">
							<Input required="silent" placeholder="Username" componentClass="bbl0 bbr0" bind:value={user} size="xl" autoFocus />
							<Input required="silent" type="password" placeholder="Password" componentClass="btl0 btr0" bind:value={pass} size="xl" onKeyUp={(e)=> {e.key == "Enter" ? userLogin : undefined} } />
							<p class="loginNote">Never share your login credentials with anyone else.</p>
							<Button text={_.GetLabel("Login")} validate="_login" kind="primary" size="xl" className="w100" onClick={userLogin} />
						</div>

						<Link text="Forgot Password?" className="loginNote" kind="white" onClick={()=>switchMode("recover")} />
						<!-- <Link text="Request KYC" className="loginNote" onClick={()=>switchMode("kyc")} />
						<Link text="Register" className="loginNote" onClick={()=>switchMode("register")} /> -->
					{:else}
						<Button text="Logoff" kind="primary" size="lg" className="w100" onClick={userLogoff} />
						<!-- <Button text="Switch" kind="primary" size="lg" className="w100" onClick={switchUser} /> -->
					{/if}
				</div>
			{/if}

			<!-- 2FA -->
			{#if loginObj && ask2FA}
				<div class="_2fa d-flex flex-column align-content-center align-items-center w100 bg-white b-r shadow-normal">
					<h5 class="db p30 text-center mb-0">Two-Factor Authentication</h5>
					<hr class="w100 m0 p0"/>
					<div class="w100 p30">
						<h6 class="AlignCenter">Enter Your Token</h6>
						<p class="db fs90 text-center">Enter the six-digit token that the app generated for you.</p>
						<div class="_2faTokenB AlignCenter dt">
							<div class="d-flex justify-content-center mb-3 align-items-stretch">
								<Input type="number" selectAll autocomplete="off" placeholder="Your Token" size="xl" componentClass="btr0 bbr0 text-center" bind:value={two2faCode} autoFocus className="w50" onKeyUp={(e)=> {e.key == "Enter" ? submit2FA : undefined}} />
								<Button text="Login" size="xl" className="btl0 bbl0" onClick={submit2FA} />
							</div>
							<div class="d-flex align-items-center justify-content-center mmt-2">
								<Checkbox text="Remember this device" className="mmt-2" bind:checked={rememberDevice}  />
							</div>
						</div>
					</div>
				</div>
				<Link text="Cancel" className="loginNote AlignCenter mt-1" kind="white" onClick={userLogoff} />
			{/if}
			{#if loginObj && create2FA}
				<div class="_2faCreate d-flex flex-column align-content-center align-items-center w100 bg-white b-r shadow-normal">
					<div class="w100 p30 text-center">
						<h5 class="db text-center mb-3">Two-Factor Authentication</h5>
						<p class="fs90 mb-0 text-center maxw70 AlignCenter mmaxw100">Your accounts needs a 2FA protection in order to login. Please scan the QR code generated, or enter key manually into your Google Authenticator application.</p>
					</div>
					<hr class="w100 m0 p0"/>
					<div class="w100 p30">
						<div class="row g-3">
							<div class="col-12 col-md-4 text-center">
								<Label text="Step 1" className="mb-1" />
								<h6 class="db w100 mb-3">Get the Authenticator App</h6>
								
								<img class="w75 mb-4" src="/ui/src/content/images/google-auth.png" alt="Google Authenticator Logo" />

								<div class="dt wa AlignCenter">
									<Link className="fl cl me-1" href="https://apps.apple.com/us/app/google-authenticator/id388497605" target="_new">
										<img width="80" src="/ui/src/content/images/apple-store.svg" alt="Google Authenticator App - Apple Store" />
									</Link>
									<Link className="fl cr" href="https://play.google.com/store/apps/details?id=com.google.android.apps.authenticator2&hl=sl&gl=US" target="_new">
										<img width="90" src="/ui/src/content/images/googe-play.svg" alt="Google Authenticator App - Google Play" />
									</Link>
								</div>
							</div>
							<div class="col-12 col-md-4 text-center">
								<Label text="Step 2" className="mb-1" />
								<h6 class="db w100">Scan this QR code</h6>
								<img class="w80 AlignCenter" src={loginObj.data.url} alt="Authenticator QR Code" />
								<Link text="Can't scan?" className="AlignCenter dib" onClick={()=>showManual2FA = true} />
								{#if showManual2FA}
									<span class="fs100 mt-1 mb-2 db t-6">Enter the code manually</span>
									<div class="d-flex gap-2">
										<Input value={loginObj.data.entryKey} componentClass="round text-center t-6" selectAll readOnly />
										<Button icon="clipboard" size="sm" kind="default" clipboard={loginObj.data.entryKey} />
									</div>
								{/if}
							</div>
							<div class="_2faEnterNew col-12 col-md-4 text-center">
								<Label text="Step 3" className="mb-1" />
								<h6 class="db w100">Set up Authenticator</h6>
								<p class="mb-4 db">Enter the six-digit token that the app generated for you.</p>
								<Input size="xl" required componentClass="text-center" className="mb-2" placeholder="Token" bind:value={two2faCode} onKeyUp={(e)=> {e.key == "Enter" ? submit2FA : undefined}}/>
								<Button text="Confirm" size="xl" className="w100" validate="_2faEnterNew" onClick={submit2FA} />
							</div>

						</div>
					</div>
				</div>
			{/if}

			<!-- SELECT COMPANY -->
			{#if loginObj && companyList}
			<div class="_company d-flex flex-column align-content-center align-items-center w100 bg-blur b-r shadow-normal">
				<div class="c_head w100 p20 bg-blur d-flex flex-column align-items-center justify-content-center b-r-t-l b-r-t-r ss z10">
					<h6 class="mb0">Choose a Customer</h6>
					<div class="d-flex gap-2 mt-3 w100">
						{#if companyList.groups.length > 0}
							<Dropdown placeholder="Filter by Group" className="flex-1" forceDefault={[{"text":"All", "value":""}]} items={companyList.groups} bind:selectedValue={companyFilter}/>
						{/if}
						<Search element="companyList" size="lg" className="w100" child="company_btn"/>
					</div>
				</div>
				<div id="companyList" class="companyList w100 p20 shadow-normal">
					{#if companyList["pinned"].length > 0}
						<ul>
							{#each companyList["pinned"] as company,i}
							{#if !companyFilter || (companyFilter && companyFilter == company["tag"])}
							<li>
								<div class="br mb-2 p-r company_btn" on:click|preventDefault={()=>selectCustomer(company["id"])}>
									<div class="w100 db company_btn_i d-flex flex-column justify-content-center align-items-center">
										<Link icon="pin-unset" className="text-muted p-a l0 l-l c_pin active" iconSize="xs" onClick={()=>companyPin(false,i,company["id"])} />
										<span class="tag db t-6 fs80 text-muted w100">{company["tag"]}</span>
										<span class="name db t-6 w100 text-muted">{company["name"]}</span>
									</div>
								</div>
							</li>
							{/if}
							{/each}
						</ul>
					{/if}
					{#if companyList["pinned"].length > 0 &&  companyList["notpinned"].length > 0}
					<br>
					{/if}
					{#if companyList["notpinned"].length > 0}
						<ul>
							{#each companyList["notpinned"] as company,i}
							{#if !companyFilter || (companyFilter && companyFilter == company["tag"])}
							<li>
								<div class="br mb-2 p-r company_btn" on:click|preventDefault={()=>selectCustomer(company["id"])}>
									<div class="w100 db company_btn_i d-flex flex-column justify-content-center align-items-center">
										<Link icon="pin-set" className="text-muted p-a l0 l-l c_pin" iconSize="sm" onClick={()=>companyPin(true,i,company["id"])}/>
										<span class="tag db t-6 fs80 text-muted w100">{company["tag"]}</span>
										<span class="name db t-6 w100 text-muted">{company["name"]}</span>
									</div>
								</div>
							</li>
							{/if}
							{/each}
						</ul>
					{/if}
				</div>
				<div class="w100 p20">
					<Button text="Logoff" kind="default" className="btn-w1 AlignCenter" onClick={userLogoff} />
				</div>
			</div>
			{/if}

			<!-- SECURITY QUESTIONS -->
			{#if loginObj && askQuestions}
			<div class="_secQ d-flex flex-column align-content-center align-items-center w100 bg-white b-r shadow-normal">
				<div class="w100 p30 text-center">
					<h5 class="db text-center mb-2">Set Security Questions</h5>
					<p class="fs90 mb-0">Providing security questions and answers is required. You will need to enter them for high-risk system operations, like exporting wallet keys.</p>
				</div>
				<hr class="w100 m0 p0"/>
				<div class="w100 p30">
					<Dropdown required label="Security Question 1" placeholder="Security Question 1" className="mb-2" items={loginObj["data"][1]} itemsConstructor="text:Value,value:ID" bind:selectedValue={q1}  />
					<Input required label="Security Answer 1" placeholder="Answer 1" className="mb-4" bind:value={a1} />

					<Dropdown required label="Security Question 2" placeholder="Security Question 2" className="mb-2" items={loginObj["data"][2]} itemsConstructor="text:Value,value:ID" bind:selectedValue={q2}  />
					<Input required label="Security Answer 2" placeholder="Answer 2" className="mb-4" bind:value={a2} />

					<Dropdown required label="Security Question 3" placeholder="Security Question 3" className="mb-2" items={loginObj["data"][3]} itemsConstructor="text:Value,value:ID" bind:selectedValue={q3}  />
					<Input required label="Security Answer 3" placeholder="Answer 3" className="mb-4" bind:value={a3} />

					<Button text="Continue" size="lg" className="w100" validate="_secQ" onClick={submitSecQ} />
				</div>
			</div>
			{/if}

			<!-- RESET PASSWORD -->
			{#if resetPass}
				<div class="_resetPass d-flex flex-column align-content-center align-items-center w100 bg-white b-r shadow-normal">
					<div class="w100 p30 text-center">
						<h5 class="db text-center mb-2">{_.GetLabel("Recover Your Password")}</h5>
						<p class="fs90 mb-0">{_.GetHelp("recoverPass")}</p>
					</div>
					<hr class="w100 m0 p0"/>
					<div class="w100 p30">
						<Input required label="Email Address" type="email" size="xl" placeholder="Your Email Address" className="mb-4" bind:value={resetPassEmail} onKeyUp={(e)=> {e.key == "Enter" ? requestPassResetCode : undefined}}  />
						<Button text="Recover" size="lg" className="w100" validate="_resetPass" onClick={requestPassResetCode} />
						
					</div>
				</div>
				<Link text="Cancel" className="loginNote AlignCenter mt-1" kind="white" onClick={()=>{resetPass = false; login = true}} />
			{/if}
			{#if newPassword}
				<div class="_resetPass d-flex flex-column align-content-center align-items-center w100 bg-white b-r shadow-normal">
					<div class="w100 p30 text-center">
						<h5 class="db text-center mb-2">Set a New Password</h5>
					</div>
					<hr class="w100 m0 p0"/>
					<div class="w100 p30">
						<Input required label="New Password" type="password" size="xl" className="mb-4" bind:value={pass} />
						<Input required label="Confirm Password" type="password" size="xl" className="mb-4" onKeyUp={(e)=> {e.key == "Enter" ? submitNewPassword : undefined}}  />
						<Button text="Recover" size="lg" className="w100" validate="_resetPass" onClick={submitNewPassword} />
						
					</div>
				</div>
				<Link text="Cancel" className="loginNote AlignCenter mt-1" kind="white" onClick={()=>{resetPass = false; login = true; newPassword =false}} />
			{/if}
			
		</div>		
	{/if}
	{#if registerProcess || kyc}
		<div class="_fullpage d-flex flex-1 z2 bg-lightgrey">
			<div class="_fullpage_r p30 d-flex flex-1 flex-column align-items-center justify-content-{kyc && !kycComplete ? "start" : "center"}">
				{#if registerProcess}
					<Register query={registerQuery} on:reject={()=>{resetView(); switchMode("login")}} on:success={()=>{resetView(); switchMode("login")}} />
				{/if}
				{#if kyc}
					<KYC data={loginObj} on:logout={userLogoff} on:complete={()=>kycComplete = true} />
				{/if}
				{#if !kycComplete}
					<Button text="Cancel" kind="default round btn-w1" className="mt-3" onClick={userLogoff} />
				{/if}
			</div>
		</div>
	{/if}
	<div class="altBg_w">
		<div id="altStyleBG" class="altStyle_bg z1" style="background-image:url('/ui/src/ContentTheme/{themeID}/altStyle-1.jpg');"></div>
	</div>
</main>

{#if modalOpen}
<svelte:component
    bind:open={modalOpen}
    this={modalComponent}
    data={modalData}
    {...modalProps}
/>
{/if}



<style>
	main {width:100vw; min-height:100vh; overflow:hidden;}
	.loginPage_i {max-width: 800px; }
	
	.logo_w {max-width: 800px; width:100%; }
	main.kyc .logo_w, main.register .logo_w {width:36%;}
	.logo {max-width: 200px; }
	main.kyc .logo {position:fixed; top:50%;}

	.altBg_w {max-height:100%; height:100%; width:100%; z-index: 1; position:Absolute; overflow:hidden !important;}

	.altStyle_bg {background: lightblue; display: block;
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
    -webkit-animation: breath 115s linear infinite;}
	.altStyle_bg::before {content:""; opacity: 0; transition: all 1.4s ease; }
	main.kyc .altStyle_bg, main.register .altStyle_bg {width:36%; transition:all 0.3s ease;}
	main.kyc .altStyle_bg:before, main.register .altStyle_bg:before {content: "";display: block;width: 100%;height: 100%;position: absolute;top: 0;left: 0;z-index: 5;opacity: 0.4;background: rgb(3,22,88);background: -moz-linear-gradient(41deg, rgba(3,22,88,1) 0%, rgba(33,78,226,1) 100%);background: -webkit-linear-gradient(41deg, rgba(3,22,88,1) 0%, rgba(33,78,226,1) 100%);background: linear-gradient(41deg, rgba(3,22,88,1) 0%, rgba(33,78,226,1) 100%);}
	:global(.loginNote) {display: block;color: white !important;text-align: center;padding: 10px 0; margin:0;font-size: 13px;font-weight: 600;text-shadow: 1px 2px 5px rgb(0 0 0 / 60%)}

	._login {max-width:400px;}
	:global(._login .bbInput input.error) {outline: none !important; background-color:#fff0f0 !important; }

	._company {max-width:500px;}
	.companyList {max-height:400px; overflow-x: hidden; overflow-y: auto;}
	.companyList ul {list-style: none; padding: 0; margin:0;}
	.companyList ul li > div {background: #ffffff94;border-radius: 5px;box-shadow: 0 5px 13px -10px rgb(23 50 109 / 19%);cursor: pointer;display: block;margin: 0;padding: 6px 12px;text-align: center;width: 100%;}
	.companyList ul li > div:hover {background: #fff;}
	.company_btn_i {height:34px;}
	:global(.c_pin) {margin-left:15px; opacity: 0;}
	:global(.companyList ul li > div:hover .c_pin, .c_pin.active) {opacity:0.3;}
	:global(.c_pin:hover) {opacity:1 !important;}

	._2fa {max-width: 500px;}
	._2faCreate {max-width: 860px;}
	._2faTokenB {max-width:310px;}
	:global(._2faTokenB button) {min-width: 100px;}

	._secQ {max-width: 500px;}

	._resetPass {max-width:500px;}

	._fullpage {height:100%; min-height:100vh;}
	._fullpage_r {box-shadow: -50px 0px 90px rgb(7 29 62 / 29%);}


	

</style>

