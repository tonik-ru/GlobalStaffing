<script>
  import {Checkbox, Input, Label } from '../../../services/elements';
</script>

<div class="row">

  <div class="mb-3 row">
    <label for="staticEmail" class="col-sm-4 col-form-label">New Password</label>
    <!-- <Label text='Confirm Password:' className=""/> -->
    <div class="col">
      <Input type='password' className=''/>
    </div>
  </div>
  <div class="mb-3 row">
    <label for="staticEmail" class="col-sm-4 col-form-label">Confirm Password</label>
    <!-- <Label text='Confirm Password:' className=""/> -->
    <div class="col">
      <Input type='password' className=''/>
    </div>
  </div>
  <div class="mb-3 row">
    <label for="staticEmail" class="col-sm-4 col-form-label">Force Reset</label>
    <!-- <Label text='Confirm Password:' className=""/> -->
    <div class="col">      
      <Checkbox checked={true} className='mt-3'/>
    </div>
  </div>
</div>
