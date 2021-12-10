<script>
  import {accountInformation, themeID} from '../../../src/services/utilities/stores'
  import _ from '../../../src/services/utilities/languages';
  import {userLogoff, Login, LoginInterface, loginScreen, loginState} from '../../../src/components/Login/services';

  const core = new Login;
</script>

<ion-content fullscreen>
  <ion-item>
    <ion-input placeholder="Username"></ion-input>
  </ion-item>
  <ion-item>
    <ion-input placeholder="Password"></ion-input>
  </ion-item>
  <ion-button expand="full">Login</ion-button>
</ion-content>

<style>
</style>