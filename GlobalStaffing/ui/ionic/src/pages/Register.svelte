<script>
  import { onMount } from 'svelte';
  import {accountInformation, themeID} from '../../../src/services/utilities/stores'
  import _ from '../../../src/services/utilities/languages';
  import {userLogoff, Login, LoginInterface, loginScreen, loginState} from '../../../src/components/Login/services';

  const core = new Login;

  let username;

  setTimeout(() => {
    username.setFocus();
  }, 1000);
</script>

<ion-content fullscreen>
  <div class="container ion-padding">
    <ion-item lines="none">
      <ion-input placeholder="Email"></ion-input>
    </ion-item>
    <ion-item lines="none">
      <ion-input placeholder="First name"></ion-input>
    </ion-item>
    <ion-item lines="none">
      <ion-input placeholder="Last name"></ion-input>
    </ion-item>
    <ion-item lines="none">
      <ion-input placeholder="Phone"></ion-input>
    </ion-item>
    <ion-item lines="none">
      <ion-input placeholder="Username"></ion-input>
    </ion-item>
    <ion-item lines="none">
      <ion-input placeholder="Password"></ion-input>
    </ion-item>
    <ion-item lines="none">
      <ion-input placeholder="Confirm Password"></ion-input>
    </ion-item>
    <p class="warning">Never share your login credentials with anyone else.</p>
    <ion-button expand="full" shape="round">Register</ion-button>
  </div>
</ion-content>

<style>
  .container {
    margin-top: 50px;
  }
  ion-item {
    margin-top: 20px;
    --background: transparent;
  }
  ion-input {
    --padding-start: 20px !important;
    border: 1px solid lightgray;
    border-radius: 10px;
  }
  .warning {
    margin-top: 15px;
  }
</style>