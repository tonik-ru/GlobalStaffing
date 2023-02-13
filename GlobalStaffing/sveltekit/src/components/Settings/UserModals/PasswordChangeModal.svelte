<script lang="ts">
	import { Checkbox, Input, Label } from '../../../services/elements';
	import { SettingsInterface } from '../services';
	import { device } from '../../../services/utilities/general';
</script>

<div class="row" id="changePasswordModal">
	<div class="mb-3 row">
		<div class="col-md-4">
			<Label text="Old Password *" className="col-form-label" />
		</div>
		<div class="col-md-8">
			<Input required="ignorePattern" type="password" className="" bind:value={$SettingsInterface.data.passwordObj.passwordOld} />
		</div>
	</div>

	<div class="mb-3 row">
		<div class="col-md-4">
			<Label text="New Password *" className="col-form-label" />
		</div>
		<div class="col-md-8">
			<Input required type="password" className="" bind:value={$SettingsInterface.data.passwordObj.passwordNew} />
		</div>
	</div>
	<div class="mb-3 row">
		<div class="col-md-4">
			<Label text="Confirm Password *" className="col-form-label" />
		</div>
		<div class="col-md-8">
			<Input required type="password-confirm" className="" bind:value={$SettingsInterface.data.passwordObj.confirmPassword} />
		</div>
	</div>
	<div class="mb-3 d-flex flex-row" class:row={$device.desktop}>
		<div class="col-md-4">
			<Label text="Force Reset" className="col-form-label" />
		</div>
		<div class="col-8">
			<Checkbox className={$device.desktop ? ' mt-2' : 'mt-1 ms-2'} bind:checked={$SettingsInterface.data.passwordObj.forceReset} />
		</div>
	</div>
</div>
