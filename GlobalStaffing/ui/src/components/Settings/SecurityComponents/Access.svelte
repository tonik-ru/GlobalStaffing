<script>

import {Button, Input} from '../../../services/elements';
import _ from '../../../services/utilities/languages';

</script>
<div class='bg-white'>
  <h5 class='my-4'>{_.GetLabel('Password')}</h5>
    <div class="mb-3">
      <Input type="password" label="Old Password" />
    </div>
    <div class="mb-3">
      <Input type="password" label="New Password" />
    </div>
    <div class="mb-3">
      <Input type="password" label="Confirm Password" />
    </div>
    <Button text='Change Password' className="px-5 mt-3"/>
  <hr>
  <h5 class='my-4'>{_.GetLabel('PIN code')}</h5>
    <div class="mb-3">
      <Input type="password" label="New PIN" />
    </div>
    <div class="mb-3">
      <Input type="password" label="Confirm PIN" />
    </div>
    <Button text='Create PIN' className="px-5 mt-3"/>
  <hr>
  <h5 class='my-4'>{_.GetLabel('Two-Factor Authentication')}</h5>
  <p>Once reset, you will be prompted to relogin.</p>
  <Button text='Reset Code' className="px-5 mt-3"/>


</div>
