<script>

  import {Button, Input} from '../../../services/elements';
  import _ from '../../../services/utilities/languages';
  import {UserSettings} from '../services';
  import {Validate} from '../../../services/utilities/validate';

  let coerSettings = new UserSettings;

  const changePassword = async () => {

  }
  const createPIN = async () => {

  }

</script>

<div class='bg-white'>
  <div id='changePassword'>
    <h5 class='my-4'>{_.GetLabel('Password')}</h5>
    <div class="mb-3">
      <Input type="password" label="Old Password" required />
    </div>
    <div class="mb-3">
      <Input type="password" label="New Password" required />
    </div>
    <div class="mb-3">
      <Input type="password" label="Confirm Password" required />
    </div>
    <Button text='Change Password' className="px-5 mt-3" validate="changePassword" onClick={changePassword()} />
  </div>

  <hr>
  <div id='createPIN'>
    <h5 class='my-4'>{_.GetLabel('PIN code')}</h5>
    <div class="mb-3">
      <Input type="password" label="New PIN" required />
    </div>
    <div class="mb-3">
      <Input type="password" label="Confirm PIN" required />
    </div>
    <Button text='Create PIN' className="px-5 mt-3" validate="createPIN" onClick={createPIN()} />
  </div>
  <hr>
  <h5 class='my-4'>{_.GetLabel('Two-Factor Authentication')}</h5>
  <p>Once reset, you will be prompted to relogin.</p>
  <Button text='Reset Code' className="px-5 mt-3" onClick={coerSettings.reset2FA()} />


</div>
