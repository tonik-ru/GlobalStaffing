<script lang="ts">
	import _ from '../../services/utilities/languages';
	import {StoreSettings} from './../../services/utilities/general'
	import fetch from '../../services/utilities/fetch'
	import {FormatString} from '../../services/utilities/format';
	import {Button,Context, DataGrid, Label, Link, Device, Input, Dropdown, Search, Checkbox} from './../../services/elements'
	import { isMobile } from '../../services/tools';
	import {collectFingerprint} from './../../services/utilities/fingerprint';
	import { createEventDispatcher, onMount } from 'svelte';
	import {getCookie,deleteCookie,setCookie} from '../../services/utilities/cookie'

	export let query : string = "";

	/*
	Public Enum eRegisterStep As Integer
		None = 0
		Start = 1
		VerifyCaptcha = 2
		VerifyRegistrationInfo = 3
		Register = 4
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

	let modalOpen = false;
	let modalProps = {};
	let modalComponent;
	let modalData = [];

	let registerObj;
	let passObj = {};

	let terms = false;
	let register = false;
	let security = false;
	
	let tempID;
	let email;
	let fName;
	let lName;
	let phone;
	let userName;
	let pass;
	let passConfirm;
	let inviteKey = query && query.indexOf("invite=") > -1 ? query.split("invite=")[1] : "";
	let registerKey = query && query.indexOf("register=") > -1 ? query.split("register=")[1] : "";
	let q1,q2,q3,a1,a2,a3;

	const userRegister = async (object?) => {
		
		if (inviteKey) {
			passObj["inviteData"] = inviteKey;
		} else if (registerKey) {
			passObj["registerKey"] = registerKey;
		}
		if(tempID) {
			passObj["tempID"] = tempID;
		}

		const response = await fetch.POSTJSON("usersRegister", passObj);
		if (response.ok) {
			registerObj = await response.json();

			if (registerObj.tempID) {
				tempID = registerObj.tempID;
			}

			// REGISTER STEP 1 - TERMS
			if (registerObj.privacy && registerObj.terms) {
				resetView();
				terms = true;
			}

			// REGISTER STEP 2 - REGISTER FORM
			if (registerObj.questions) {
				resetView();
				register = true;
			}

			console.log(registerObj);
		} else {
			modalData = await response.json();
			import('../modals/Error.svelte').then(res => {
				modalComponent = res.default;
				modalOpen = true;
			});
		}
	}

	const wizardStep = async (step) => {
		if (step == 1) {
			terms = true;
		}
		if (step == 2) {
			// REG FORM
			passObj["wizardStep"] = 2;
			userRegister();
		}
		if (step == 3) {
			// SECURITY QUESTIONS
			security = true;
		}
		if (step == 4) {
			// REGISTER SEND
			passObj["wizardStep"] = 3;
			passObj["emailAddress"] = email;
			passObj["firstName"] = fName;
			passObj["lastName"] = lName;
			passObj["phoneDetails"] = phone;
			passObj["username"] = userName;
			passObj["password"] = pass;
			passObj["q1"] = q1;
			passObj["q2"] = q2;
			passObj["q3"] = q3;
			passObj["a1"] = a1;
			passObj["a2"] = a2;
			passObj["a3"] = a3;
			userRegister();
		}
	}

	wizardStep(1); //OPEN TERMS FIRST STEP

	const resetView = async () => {
		terms = false;
		register = false;
	}

	if (terms) {
		passObj["wizardStep"] = 1;
		userRegister();
	}

	// let tLogin = getCookie("tLogin");
	// if (tLogin) {
	// 	userLogin(); // check on load
	// }

	const userLogoff = async () => {
		const response = await fetch.POSTJSON("usersLogoff", {});
		//loginObj = undefined;
	}

	const readTerms = (type) => {
		import('../modals/Empty.svelte').then(res => {
			modalComponent = res.default;
			modalProps["title"] = type == 1 ? _.GetLabel("Terms of Use") : _.GetLabel("Privacy Policy");
			modalProps["text"] = type == 1 && registerObj.terms ? registerObj.terms : registerObj.privacy ? registerObj.privacy : ""; 
			modalProps["width"] = 1000;
			modalOpen = true;
		});
	}

	// const recaptcha = async () => {
	// 	import('recaptcha-v3')
	// 	.then(module => {
	// 		module.default.load("6LcD6cwUAAAAALmBvFp7ggHMhdqYHkcBfnVaFAxy").then((recaptcha) => {
	// 			recaptcha.execute('<action>').then((token) => {
	// 				console.log(token)
	// 			});
	// 		});
	// 		// load("6LcD6cwUAAAAALmBvFp7ggHMhdqYHkcBfnVaFAxy").then((recaptcha) => {
  	// 		// 	recaptcha.execute('<action>').then((token) => {
    //   		// 	console.log(token) // Will print the token
    // 		// })
	// 	});
	// }

	// recaptcha()

	//userLogin();
</script>

<!-- ##################### -->


			{#if terms}
				<div class="_terms d-flex flex-column align-content-center align-items-center w100 bg-white b-r shadow-normal">
					<div class="w100 p30 text-center">
						<h5 class="db text-center mb-0">{_.GetLabel("Terms of Use")}</h5>
					</div>
					<hr class="w100 m0 p0"/>
					<div class="w100 p30">
						<Checkbox required className="mb-4">
							<span class="db t-6 fs110">{_.GetLabel("Terms of Use")}</span>
							{_.GetHelp("termsInfo")}
							<Link text="Read {_.GetLabel("Terms of Use")}" onClick={()=>readTerms(1)} />
						</Checkbox>

						<Checkbox required className="mb-4">
							<span class="db t-6 fs110">{_.GetLabel("Privacy Policy")}</span>
							{_.GetHelp("privacyInfo")}
							<Link text="Read {_.GetLabel("Privacy Policy")}" onClick={()=>readTerms(2)} />
						</Checkbox>

						<Button text="Continue" size="xl" className="w100" validate="_terms" onClick={()=>wizardStep(2)} />
					</div>
				</div>
			{/if}

			{#if register}
				<div class="regSteps w100 mb-4 d-flex flex-row align-items-center">
					<span class="flex-1 {!security ? "active" : "done"}"><i></i>{_.GetLabel("User")}</span>
					<span class="flex-1 {security ? "active" : ""}"><i></i>{_.GetLabel("Security")}</span>
					<span class="flex-1"><i></i>{_.GetLabel("Verification")}</span>
				</div>

				<div class="_register d-flex flex-column p30 align-content-center align-items-center w100 bg-white b-r shadow-normal">

					<div id="reg_1" class="w100 flex-column  {security ? "d-none" : "d-flex"}">
						<h5 class="db text-center mb-4">{_.GetLabel("New User Information")}</h5>
	
						<Input className="w100 mb-3" type="email" label={_.GetLabel("Email Address")} required bind:value={email} />
						<Input className="w100 mb-3" label={_.GetLabel("First Name")} required bind:value={fName}  />
						<Input className="w100 mb-3"label={_.GetLabel("Last Name")} required bind:value={lName} />
						<Input className="w100 mb-3" type="tel" label={_.GetLabel("Mobile Phone")} required bind:value={phone} />
						<Input className="w100 mb-3" label={_.GetLabel("Username")} required bind:value={userName} />
						<Input className="w100 mb-3" type="password" label={_.GetLabel("Password")} required bind:value={pass} />
						<Input className="w100 mb-3" type="password" label={_.GetLabel("pConfirmPass")} required bind:value={passConfirm} />
	
						<Button text="Continue" size="xl" className="w100" validate="reg_1" onClick={()=>wizardStep(3)} />
					</div>

					<div id="reg_2" class="w100 flex-column  {security ? "d-flex" : "d-none"}">
						<h5 class="db text-center mb-4">Security Questions</h5>
						<p class="fs90 mb-4">Providing security questions and answers is required. You will need to enter them for high-risk system operations, like exporting wallet keys.</p>

							<Dropdown required label="Security Question 1" placeholder="Security Question 1" className="mb-2" items={registerObj.questions[1]} itemsConstructor="text:Value,value:ID" bind:selectedValue={q1}  />
							<Input required label="Security Answer 1" placeholder="Answer 1" className="mb-4 w100" bind:value={a1} />

							<Dropdown required label="Security Question 2" placeholder="Security Question 2" className="mb-2" items={registerObj.questions[2]} itemsConstructor="text:Value,value:ID" bind:selectedValue={q2}  />
							<Input required label="Security Answer 2" placeholder="Answer 2" className="mb-4 w100" bind:value={a2} />

							<Dropdown required label="Security Question 3" placeholder="Security Question 3" className="mb-2" items={registerObj.questions[3]} itemsConstructor="text:Value,value:ID" bind:selectedValue={q3}  />
							<Input required label="Security Answer 3" placeholder="Answer 3" className="mb-4 w100" bind:value={a3} />
	
						<Button text="Continue" size="xl" className="w100" validate="reg_2" onClick={()=>wizardStep(3)} />
					</div>
				</div>
			{/if}



{#if modalOpen}
<svelte:component
    bind:open={modalOpen}
    this={modalComponent}
    data={modalData}
    {...modalProps}
/>
{/if}



<style>
	
	._terms {max-width:600px;}

	._register {max-width:650px;}
	.regSteps {max-width:850px;}
	.regSteps > span { font-size: 12px; font-weight: 600; position: relative; display: table-cell; text-align: center; vertical-align: middle; padding-top: 5px; color: #bec6d0; }
	.regSteps > span::before { content: ""; display: block; width: 16px; height: 16px; z-index: 2; background: #ececec; border-radius: 50%; position: absolute; top: -20px; left: calc(50% - 8px); }
	.regSteps > span::after { content: ""; display: block; width: 100%; height: 2px; position: absolute; top: -13px; left: 50%; background: #eaeaea; }
	.regSteps > span.done { color: #51af2b; }
	.regSteps > span.done::before { width: 24px; height: 24px; top: -24px; left: calc(50% - 12px); background: url(/ui/src/content/icons/check-white.svg) center center no-repeat #77d351; background-size: 13px 13px; }
	.regSteps > span.done::after { background: #77d351; }
	.regSteps > span.active { color: #13171E; }
	.regSteps > span.active:before { background:white;}
	.regSteps > span.active i { border-width: 3px; background: white; border-radius: 50%; width: 19px; height: 19px; display: block; position: absolute; top: -22px; z-index: 1; left: calc(50% - 10px); }
	.regSteps > span.active i::after { content: ''; position: absolute; top: -2px; left: -2px; width: 24px; height: 24px; background: linear-gradient(60deg, #f79533, #f37055, #ef4e7b, #a166ab, #5073b8, #1098ad, #07b39b, #6fba82); border-radius: 50%; z-index: -1; animation: animatedgradient 3s ease alternate infinite; -webkit-animation: animatedgradient 3s ease alternate infinite; background-size: 300% 300%; }

	@keyframes animatedgradient {
		0% { background-position: 0% 50%; }
		50% { background-position: 100% 50%; }
		100% { background-position: 0% 50%; }
	}
	@-webkit-keyframes animatedgradient {
		0% { background-position: 0% 50%; }
		50% { background-position: 100% 50%; }
		100% { background-position: 0% 50%; }
	}

	.regSteps > span:last-of-type::after { display:none;}


</style>

