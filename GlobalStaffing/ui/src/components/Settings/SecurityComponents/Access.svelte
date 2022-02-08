<script>

  import {Button, Input} from '../../../services/elements';
  import _ from '../../../services/utilities/languages';
  import {UserSettings} from '../services';
  import {Validate} from '../../../services/utilities/validate';
  import AuthCheckModal from '../../modals/AuthCheck.svelte';

  let coerSettings = new UserSettings;
  
  let passwordObj = {
    passwordOld: null,
    passwordNew: null,
    confirmPassword: null
  }

  let txtPinOld = null;
  let txtPinNew = null;
  let txtPinConfirm = null;

  const changePassword = async () => {
    passwordObj.resetRequired = false;
    passwordObj.userID = -1;
    passwordObj.authentication = {};

    await coerSettings.changePassword(newPassObj);

  }
  const createPIN = async () => {
    let newPinObj = [
      {txtPinNew, txtPinConfirm, id: -1}
    ];

    await coerSettings.changePin(newPinObj);
  }

  const reset2FA = async () =>{
    let res = await coerSettings.reset2FA();
    handleAuthCheck(res);
  }

  const handleAuthCheck = async (res) => {
    var hasAuthCheck = Object.keys(res.authentication).some(k => res.authentication[k]);
    console.log(hasAuthCheck)
    if(hasAuthCheck){
      authObject = res.authentication;
      // openModal = true;
      needAuthCheck = true;
      return;
    }
  }
  let needAuthCheck = false;
  let authObject;
  let authCheck;

</script>

<div class='bg-white'>
  <div id='changePassword'>
    <h5 class='my-4'>{_.GetLabel('Password')}</h5>
    <div class="mb-3">
      <Input type="password" label={_.GetLabel("Old Password")} bind:value={passwordObj.passwordOld} required />
    </div>
    <div class="mb-3">
      <Input type="password" label={_.GetLabel("New Password")} bind:value={passwordObj.passwordNew} required />
    </div>
    <div class="mb-3">
      <Input type="password" label={_.GetLabel('pConfirmPass')} bind:value={passwordObj.confirmPassword} required />
    </div>
    <Button text={_.GetLabel('Change Password')} className="px-5 mt-3" validate="changePassword" onClick={changePassword} />
  </div>

  <hr>
  <div id='createPIN'>
    <h5 class='my-4'>{_.GetLabel('PIN code')}</h5>
    <div class="mb-3">
      <Input type="text" label={_.GetLabel("New PIN")} bind:value={txtPinNew} required />
    </div>
    <div class="mb-3">
      <Input type="text" label={_.GetLabel("Confirm PIN")} bind:value={txtPinConfirm} required />
    </div>
    <Button text={_.GetLabel('Create PIN')} className="px-5 mt-3" validate="createPIN" onClick={createPIN} />
  </div>
  <hr>
  <h5 class='my-4'>{_.GetLabel('Two-Factor Authentication')}</h5>
  <p>Once reset, you will be prompted to relogin.</p>
  <Button text={_.GetLabel('Reset Code')} className="px-5 mt-3" onClick={reset2FA} />


</div>

{#if needAuthCheck}
<AuthCheckModal bind:authCheck bind:needToCheck={authObject} on:close={() => needAuthCheck = false} bind:openModal={needAuthCheck} on:submit={()=> submitAuthCheck() } />

{/if}
