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

	let inviteKey = query && query.indexOf("invite=") > -1 ? query.split("invite=")[1] : "";
	let registerKey = query && query.indexOf("register=") > -1 ? query.split("register=")[1] : "";

	const userRegister = async (object?) => {
		
		if (inviteKey) {
			passObj["inviteData"] = inviteKey;
		} else if (registerKey) {
			passObj["registerKey"] = registerKey;
		}

		const response = await fetch.POSTJSON("usersRegister", passObj);
		if (response.ok) {
			registerObj = await response.json();

			// REGISTER STEP 1 - TERMS
			if (registerObj.privacy && registerObj.terms) {
				resetView();
				terms = true;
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
	}

	wizardStep(1); //OPEN TERMS FIRST STEP

	const resetView = async () => {
		terms = false;
	}

	if (terms) {
		passObj["wizardStep"] = 1;
		userRegister()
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

						<Button text="Continue" size="lg" className="w100" validate="_terms" onClick={wizardStep(2)} />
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

</style>

