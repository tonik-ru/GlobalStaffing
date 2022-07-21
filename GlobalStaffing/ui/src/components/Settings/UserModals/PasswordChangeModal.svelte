<script>
	import { Checkbox, Input } from '../../../services/elements';
	import { SettingsInterface } from '../services.ts';
</script>

<div class="row">
	<div class="mb-3 row">
		<label for="oldPassword" class="col-sm-4 col-form-label">Old Password</label>
		<!-- <Label text='Confirm Password:' className=""/> -->
		<div class="col">
			<Input type="password" className="" bind:value={$SettingsInterface.data.passwordObj.passwordOld} />
		</div>
	</div>

	<div class="mb-3 row">
		<label for="newPassword" class="col-sm-4 col-form-label">New Password</label>
		<!-- <Label text='Confirm Password:' className=""/> -->
		<div class="col">
			<Input type="password" className="" bind:value={$SettingsInterface.data.passwordObj.passwordNew} />
		</div>
	</div>
	<div class="mb-3 row">
		<label for="confirmPassword" class="col-sm-4 col-form-label">Confirm Password</label>
		<!-- <Label text='Confirm Password:' className=""/> -->
		<div class="col">
			<Input type="password" className="" bind:value={$SettingsInterface.data.passwordObj.confirmPassword} />
		</div>
	</div>
	<div class="mb-3 row">
		<label for="forceReset" class="col-sm-4 col-form-label">Force Reset</label>
		<!-- <Label text='Confirm Password:' className=""/> -->
		<div class="col">
			<Checkbox className="mt-3" bind:checked={$SettingsInterface.data.passwordObj.forceReset} />
		</div>
	</div>
</div>
