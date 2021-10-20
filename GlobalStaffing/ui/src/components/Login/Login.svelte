<script lang="ts">
	import _ from '../../services/utilities/languages';
	import fetch from '../../services/utilities/fetch'
	import {FormatString} from '../../services/utilities/format';
	import {Button,Context, DataGrid, Label, Link, Device, Input} from './../../services/elements'
	import PageTitle from './../PageTitle.svelte';
	import { isMobile } from '../../services/tools';
	import {collectFingerprint} from './../../services/utilities/fingerprint'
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

	let modalOpen = false;
	let modalComponent;

	let user;
	let pass;
	let fp;
	let cusID;
	async function userLogin() {
		if (collectFingerprint()) {
			fp = collectFingerprint()
		}
		const response = await fetch.POSTJSON("usersLogin", {userid:user, pass:pass, fingerprint:fp});
		if (response.ok) {
			let loginObj = await response.json();
			console.log(loginObj);
			

		}
	}
	
	const userLogoff = async () => {
		const response = await fetch.POSTJSON("usersLogoff", {});
	}

	const selectCustomer = async () => {
		const response = await fetch.POSTJSON("usersLogin", {customerID:cusID});
	}

	//userLogin();



</script>

<!-- ##################### -->

<div class="container-fluid">
	
<div>
	User: <Input placeholder="Username" bind:value={user} />
	Password: <Input type="password" placeholder="Password" bind:value={pass} />
	<Button text="Login" kind="primary" className="w100" onClick={()=>userLogin()} />
</div>

<Link text="Logoff" onClick={userLogoff} />

<div>
	CustomerID
	<Input placeholder="Customer" bind:value={cusID} />
	<Button text="Customer Select" kind="primary" onClick={selectCustomer} />
</div>

<div id="altStyleBG" class="altStyle_bg" style="background-image:url('/ContentTheme/1//altStyle-1.jpg');"></div>

</div>

