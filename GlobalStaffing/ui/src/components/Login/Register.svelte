<script lang="ts">
	import _ from '../../services/utilities/languages';
	import {StoreSettings} from './../../services/utilities/general'
	import fetch from '../../services/utilities/fetch'
	import {FormatString} from '../../services/utilities/format';
	import {Button,Context, DataGrid, Label, Link, Device, Input, Dropdown, Search} from './../../services/elements'
	import { isMobile } from '../../services/tools';
	import {collectFingerprint} from './../../services/utilities/fingerprint';
	import { createEventDispatcher } from 'svelte';
	import {getCookie,deleteCookie,setCookie} from '../../services/utilities/cookie'

	export let query : string = "";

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

	let modalOpen = false;
	let modalProps;
	let modalComponent;
	let modalData = [];

	let registerObj;
	let passObj = {};

	let terms = true;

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

			console.log(registerObj);
		} else {
			modalData = await response.json();
			import('../modals/Error.svelte').then(res => {
				modalComponent = res.default;
				modalOpen = true;
			});
		}
	}

	if (terms) {
		userRegister()
	}

	// let tLogin = getCookie("tLogin");
	// if (tLogin) {
	// 	userLogin(); // check on load
	// }

	const resetView = async () => {
		//ask2FA = false;
		//askQuestions = false;
	}
	
	const userLogoff = async () => {
		const response = await fetch.POSTJSON("usersLogoff", {});
		//loginObj = undefined;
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

<div class="registerPage_i z2 w100 d-flex flex-column align-items-center justify-content-center">
	{#if terms}

	{/if}
</div>


{#if modalOpen}
<svelte:component
    bind:open={modalOpen}
    this={modalComponent}
    data={modalData}
    {...modalProps}
/>
{/if}



<style>
	.registerPage_i {max-width: 800px;}
</style>

