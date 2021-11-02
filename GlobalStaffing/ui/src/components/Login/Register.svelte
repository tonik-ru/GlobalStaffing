<script lang="ts">
	import _ from '../../services/utilities/languages';
	import fetch from '../../services/utilities/fetch'
	import {Button, Link, Input, Dropdown, Checkbox, Steps, Phone} from './../../services/elements'
	import { createEventDispatcher } from 'svelte';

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
	let modalOnClose;

	let registerObj;
	let passObj = {};

	let terms = false;
	let register = false;
	let registerForm = false;
	let activeStep = "";
	
/* bind to emailAddress: "laosnejc@gmail.com"
firstName: "nate123"
lastName: "asda"*/

	let tempID;
	let email;
	let fName;
	let lName;
	let phoneN;
	let phoneC;
	let phoneDetails;
	let countryCode;
	let userName;
	let pass;
	let passConfirm;
	let inviteKey = query && query.indexOf("invite=") > -1 ? query.split("invite=")[1] : "";
	let registerKey = query && query.indexOf("register=") > -1 ? query.split("register=")[1] : "";
	let q1,q2,q3,a1,a2,a3;
	let emailCode;
	let smsCode;
	let regCompleted;

	const userRegister = async (object?) => {
		if (object) {
			passObj = object;
		}
		if (inviteKey) {
			passObj["inviteData"] = inviteKey;
		} else if (registerKey) {
			passObj["registerKey"] = registerKey;
		}
		if(tempID) {
			passObj["tempID"] = tempID;
		}
		if(phoneDetails) {
			passObj["phoneDetails"] = phoneDetails;
		}

		const response = await fetch.POSTJSON("usersRegister", passObj);
		if (response.ok) {
			registerObj = await response.json();

			if (registerObj.tempID) {
				tempID = registerObj.tempID;
			}

			if (registerObj.phoneDetails) {
				phoneDetails = registerObj.phoneDetails;
			}

			// REGISTER STEP 1 - TERMS
			if (passObj["wizardStep"] == 1) {
				resetView();
				terms = true;
			}

			// REGISTER STEP 2 - REGISTER FORM
			if (passObj["wizardStep"] == 2) {
				resetView();
				regCompleted = false;
				registerForm = true;
				register = true;

				/* prefill fields if available (invite) */
				if (registerObj["emailAddress"]) email = registerObj["emailAddress"];
				if (registerObj["firstName"]) fName = registerObj["firstName"];
				if (registerObj["lastName"]) lName = registerObj["lastName"];
				
			}

			// VERIFIED REGISTER FORM
			if (passObj["wizardStep"] == 3) {
				registerForm = false;
				activeStep = "verification";
			}

			// REGISTRATION COMPLETED // SUCCESS
			if (passObj["wizardStep"] == 4) {
				registerForm = false;
				regCompleted = true;
				
			}

			console.log(registerObj);
		} else {
			modalData = await response.json();
			import('../modals/Error.svelte').then(res => {
				modalComponent = res.default;
				modalOpen = true;
			});

			// decide either to take them back to reg step 1 (user info) or step 2 (security questions)
			if (modalData && modalData["errors"] && passObj["wizardStep"] == 3) {
				let eFirstStep;
				let eSecondStep;
				for (let er of modalData["errors"]) {
					if (er.Value2 == "q") {
						eSecondStep = true;
					} else {
						eFirstStep = true;
					}
				}
				if (eFirstStep && !eSecondStep) {
					activeStep = "user";
				} else if (!eFirstStep && eSecondStep) {
					activeStep = "security";
				} else {
					activeStep = "user";
				}
			}

			if (!inviteKey && !registerKey && terms) {
				modalOnClose = () => {
					dispatch("reject");
				}
				setTimeout(() => {
					modalOpen = false;
					modalComponent = undefined;
					dispatch("reject");
				}, 5000);
			}
		}
	}

	const wizardStep = async (step) => {
		let regParent = document.getElementById("registerFields");
		if (regParent) regParent.scrollIntoView({behavior: 'smooth'});

		if (step == 1) {
			passObj["wizardStep"] = 1;
			userRegister();
		}
		if (step == 2) {

			import('recaptcha-v3')
			.then(module => {
				module.load("6LcQeAgdAAAAALHRCmR1becUnCYrF33vBtysrnNr").then((recaptcha) => {
					recaptcha.execute('submit').then((token) => {
						try {
							passObj["captcha"] = token;
							// REG FORM
							activeStep = "user";
							passObj["wizardStep"] = 2;
							userRegister(passObj);
						} catch (e) {
							alert("Could not verify captcha. Please try again.")
						}
					});
				});
			});
	
		}
		if (step == 3) {
			// SECURITY QUESTIONS
			activeStep = "security";
			registerForm = true;
		}
		if (step == 4) {
			// REGISTER SEND
			passObj["wizardStep"] = 3;
			passObj["emailAddress"] = email;
			passObj["firstName"] = fName;
			passObj["lastName"] = lName;
			passObj["phoneCountry"] = countryCode;
			passObj["phone"] = phoneN;
			passObj["username"] = userName;
			passObj["password"] = pass;
			passObj["q1"] = q1;
			passObj["q2"] = q2;
			passObj["q3"] = q3;
			passObj["a1"] = a1;
			passObj["a2"] = a2;
			passObj["a3"] = a3;
			userRegister(passObj);
		}
		if (step == 5) {
			// ENTER SMS CODE
			passObj["wizardStep"] = 4;
			passObj["emailCode"] = emailCode;
			passObj["smsCode"] = smsCode;
			userRegister(passObj);
		}
	}

	wizardStep(1); //OPEN TERMS FIRST STEP

	const resetView = async () => {
		terms = false;
		register = false;
	}

	// step back is different from wizardStep, it won't reload API data, only handle displays
	const stepBack = (step) => {
		let regParent = document.getElementById("registerFields");
		if (regParent) regParent.scrollIntoView({behavior: 'smooth'});

		if (step == 1) {
			regCompleted = false;
			registerForm = true;
			activeStep = "user";
			passObj["wizardStep"] = 2;
		}
	}

	const login = () => {
		resetView();
		dispatch("success");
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
	<Steps
		className="mb-4 mt-4"
		steps={[
			{step: 'user', name: _.GetLabel("User")}, 
			{step: 'security', name: _.GetLabel("Security")},
			{step: 'verification', name: _.GetLabel("Verification")}
		]}
		completed={regCompleted}
		bind:activeStep
	/>

	<div id="registerFields" class="_register d-flex flex-column p30 align-content-center align-items-center w100 bg-white b-r shadow-normal">

		<div id="reg_1" class="w100 flex-column  {activeStep == "user" ? "d-flex" : "d-none"}">
			<h5 class="db text-center mb-4">{_.GetLabel("New User Information")}</h5>

			{#if registerForm}
				<Input className="w100 mb-3" size="lg" type="email" label={_.GetLabel("Email Address")} required bind:value={email} />
				<Input className="w100 mb-3" size="lg" label={_.GetLabel("First Name")} required bind:value={fName}  />
				<Input className="w100 mb-3" size="lg" label={_.GetLabel("Last Name")} required bind:value={lName} />
				<Phone className="w100 mb-3" size="lg" label={_.GetLabel("Mobile Phone")} required bind:phoneNumber={phoneN} bind:phoneCode={phoneC} bind:selectedValue={countryCode} />
				<Input className="w100 mb-3" size="lg" label={_.GetLabel("Username")} required bind:value={userName} />
				<Input className="w100 mb-3" size="lg" type="password" label={_.GetLabel("Password")} required bind:value={pass} />
				<Input className="w100 mb-3" size="lg" type="password" label={_.GetLabel("pConfirmPass")} required bind:value={passConfirm} />
			{/if}

			<Button text="Continue" size="xl" className="w100" validate="reg_1" onClick={()=>wizardStep(3)} />

		</div>

		<div id="reg_2" class="w100 flex-column  {activeStep == "security" ? "d-flex" : "d-none"}">
			<h5 class="db text-center mb-4">Security Questions</h5>
			<p class="fs90 mb-4">Providing security questions and answers is required. You will need to enter them for high-risk system operations, like exporting wallet keys.</p>
				{#if registerForm}
					<Dropdown required label="Security Question 1" placeholder="Security Question 1" className="mb-2" items={registerObj.questions[1]} itemsConstructor="text:Value,value:ID" bind:selectedValue={q1}  />
					<Input required label="Security Answer 1" size="xl" placeholder="Answer 1" className="mb-4 w100" bind:value={a1} />

					<Dropdown required label="Security Question 2" placeholder="Security Question 2" className="mb-2" items={registerObj.questions[2]} itemsConstructor="text:Value,value:ID" bind:selectedValue={q2}  />
					<Input required label="Security Answer 2" size="xl" placeholder="Answer 2" className="mb-4 w100" bind:value={a2} />

					<Dropdown required label="Security Question 3" placeholder="Security Question 3" className="mb-2" items={registerObj.questions[3]} itemsConstructor="text:Value,value:ID" bind:selectedValue={q3}  />
					<Input required label="Security Answer 3" size="xl" placeholder="Answer 3" className="mb-4 w100" bind:value={a3} />
				{/if}

				<div class="d-flex gap-2">
					<Button text="Back" kind="default btn-widi" size="xl" validate="_terms" onClick={()=>stepBack(1)} />
					<Button text="Continue" size="xl" className="w100" validate="reg_2" onClick={()=>wizardStep(4)} />
				</div>
		</div>

		{#if !regCompleted}
		<div id="reg_3" class="w100 flex-column  {activeStep == "verification" ? "d-flex" : "d-none"}">
			<h5 class="db text-center mb-4">{_.GetLabel("Enter Your Verification Codes")}</h5>
			<p class="fs90 mb-4 text-center">{_.GetHelp("emailCodeInfo")}</p>

			<Input required placeholder="Email Code" size="xl" componentClass="text-center" className="align-self-center mb-3" style="max-width:200px" bind:value={emailCode}/>
			<Input required placeholder="SMS Code" size="xl" componentClass="text-center" className="align-self-center mb-4" style="max-width:200px" bind:value={smsCode}/>
			
			<div class="d-flex gap-2">
				<Button text="Back" kind="default btn-widi" size="xl" validate="_terms" onClick={()=>wizardStep(2)} />
				<Button text={_.GetLabel("Confirm")} size="xl" className="w100" validate="reg_3" onClick={()=>wizardStep(5)} />
			</div>
					
		</div>
		{/if}

		<div id="reg_4" class="w100 flex-column  {regCompleted ? "d-flex" : "d-none"}">
			<h5 class="db text-center mb-4">Registration Successful</h5>
			<p class="fs90 mb-4 text-center">Your account has been created successfully. You can now login.</p>

			<Button text={_.GetLabel("login")} size="xl" className="w100" onClick={()=>login()} />

		</div>
	</div>
{/if}

{#if modalOpen}
<svelte:component
    bind:open={modalOpen}
    this={modalComponent}
    data={modalData}
	on:close={()=> modalOnClose ? modalOnClose() : undefined}
    {...modalProps}
/>
{/if}



<style>
	
	._terms {max-width:600px;}

	._register {max-width:650px;}

</style>

