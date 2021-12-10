<script>
  import {accountInformation, themeID} from '../../../src/services/utilities/stores'
  import _ from '../../../src/services/utilities/languages';
  import {userLogoff, Login, LoginInterface, loginScreen, loginState} from '../../../src/components/Login/services';

  const core = new Login;
</script>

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

<ion-content fullscreen>
  <main class="d-flex justify-content-center i-vc z2 p-2 p-md-0 p-r flex-column login" style="min-height:100vh">
    <div class="logo_w z2 d-flex flex-column align-items-center justify-content-center">
      <img class="logo mb-3" src="http://10.198.198.9:45455/../../../ui/src/ContentTheme/1/logo-alt.png" alt="BBA Logo">
    </div>
    <div class="loginPage_i z2 w100 d-flex flex-column align-items-center justify-content-center">
      <div class="_login d-flex flex-column align-content-center align-items-center w100 shadow-normal">
        {#if !$accountInformation.isLoggedIn}
          <div class="w100">
            <Input required="silent" placeholder="Username" componentClass="bbl0 bbr0" bind:value={core.user} size="xl" autoFocus />
            <Input required="silent" type="password" placeholder="Password" componentClass="btl0 btr0" bind:value={core.pass} size="xl" onKeyUp={(e)=> {e.key == "Enter" ? ()=>core.userLogin() : undefined} } />
            <p class="loginNote">Never share your login credentials with anyone else.</p>
            <Button text={_.GetLabel("Login")} validate="_login" kind="primary" size="xl" className="w100" onClick={()=>core.userLogin()} />
          </div>

          <Link text="Forgot Password?" className="loginNote" kind="white" onClick={()=>{loginState("reset")}} />
          <!-- <Link text="Request KYC" className="loginNote" onClick={()=>switchMode("kyc")} />
          <Link text="Register" className="loginNote" onClick={()=>switchMode("register")} /> -->
        {:else}
          <Button text="Logoff" kind="primary" size="lg" className="w100" onClick={userLogoff} />
          <!-- <Button text="Switch" kind="primary" size="lg" className="w100" onClick={switchUser} /> -->
        {/if}
      </div>
    </div>
    <div class="altBg_w">
      <div id="altStyleBG" class="altStyle_bg z1" style="background-image:url('http://10.198.198.9:45455/../../../ui/src/ContentTheme/1/altStyle-1.jpg');"></div>
    </div>
  </main>
  <!-- <div class="loginPage_i z2 w100 h100 d-flex flex-column align-items-center justify-content-center">
    <div class="_login d-flex flex-column align-content-center align-items-center w100 shadow-normal">
      <img class="logo mb-3" src="http://10.198.198.9:45455/../../../ui/src/ContentTheme/1/logo-alt.png" alt="BBA Logo">
      <input class="form-control bbl0 bbr0 xl" placeholder="Username" />
      <input class="form-control btl0 btr0 xl" placeholder="Password" />
      <p class="loginNote">Never share your login credentials with anyone else.</p>
      <button on:click={testFunc} class="btn btn-primary btn-xl w100 mt-3">{_.GetLabel("Login")}</button>
    </div>
  </div> -->
</ion-content>