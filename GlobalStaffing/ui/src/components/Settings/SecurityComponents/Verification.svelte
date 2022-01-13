<script lang="ts">
  import {Input, Button, SvgIcon, Link} from "../../../services/elements";
  import _ from '../../../services/utilities/languages';

</script>
  
  <div class="bg-white">
    <h5 class='my-4'>{_.GetLabel('Verification')}</h5>
    <p>Below information will be used to verify your identity in case you need to regain access to your account.</p>
    
    <div class="col-6">
     
        <div class="mb-3">
          <Input type="text" label={_.GetLabel("First Name")} />
        </div>
        <div class="mb-3">
          <Input type="text" label={_.GetLabel("Last Name")} />
        </div>
        <div class="mb-3 input-group">
          <Input type="email" label={_.GetLabel("Email Address")} componentClass="ht75" />
          <div class="mt-4">
            <div class="verify_check">
              <SvgIcon icon="warning-red" />
              <span class="ms-2">{_.GetLabel("NOT VERIFIED")}</span>
            </div>
            <Button kind="default" text={_.GetLabel('verify')}/>

          </div>
        </div>
        <div class="mb-3 input-group">
          <Input type="text" label={_.GetLabel("Mobile Phone")} componentClass="ht75" />
          <div class="mt-4">
            <div class="verify_check">
              <SvgIcon icon="warning-red" />
              <span class="ms-2">NOT VERIFIED</span>
            </div>
            <Button kind="default" text={_.GetLabel('verify')}/>

          </div>
        </div>

        <div class="mb-3">
          <Input type="text" label="Secret Question 1:" disabled={true} placeholder="hidden"/>
        </div>

        <div class="mb-3">
          <Input type="text" label="Secret Question 2:" disabled={true} placeholder="hidden"/>
        </div>
        <div class="mb-3">
          <Input type="text" label="Secret Question 3:" disabled={true} placeholder="hidden"/>
        </div>
        <div class="mb-3">
          <Link text={_.GetLabel("Reset Secret Questions")} icon="refresh" iconSize="xxxs" />
        </div>
        

        <div class="mb-3">
          <Input type="text" label={_.GetLabel("Email Secret Code")} />
        </div>
        <p class="fs11">
          Anti-phishing code can protect you from phishing attempts and frauds. When set, this code will be included in emails from us. Any other emails without this code are scams.
        </p>

        <Button text={_.GetLabel('Save')} className="px-5 mt-3"/>
      
      </div>
  </div>

<style>
  .fs11{
    font-size: 11px;
  }
</style>
  