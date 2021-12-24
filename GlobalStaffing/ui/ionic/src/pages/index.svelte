<script>
  // import Login from './Login.svelte';
  import {Phone} from '../../../src/services/elements'

  let phoneN;
  let phoneC;
  let countryCode;

</script>
<Phone className="w100 mb-3" size="lg" label="Mobile Phone" required bind:phoneNumber={phoneN} bind:phoneCode={phoneC} bind:selectedValue={countryCode} />
<!-- <Login /> -->