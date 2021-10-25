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

	let kycObj;
	let passObj = {};


	const userLogin = async (object?) => {
		
		const response = await fetch.POSTJSON("usersLogin", passObj);
		if (response.ok) {
			kycObj = await response.json();

			console.log(kycObj);
		} else {
			modalData = await response.json();
			import('../modals/Error.svelte').then(res => {
				modalComponent = res.default;
				modalOpen = true;
			});
		}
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
	KYC PAGE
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

