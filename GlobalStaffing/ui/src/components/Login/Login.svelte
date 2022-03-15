<script lang="ts">
    import _ from '../../services/utilities/languages';
    import { accountInformation, themeID } from '../../services/utilities/stores';
    import {
        Button,
        Link,
        Input,
        Dropdown,
        Search,
        Label,
        Checkbox,
        SvgIcon,
        ModalHandler,
    } from './../../services/elements';
    import { src, removeURLQuery, device } from '../../services/utilities/general';
    import { Regex } from '../../services/utilities/regex';
    import Register from './Register.svelte';
    import KYC from './KYC.svelte';
    import {
        userLogoff,
        forceuserLogoff,
        Login,
        LoginInterface,
        loginScreen,
        loginState,
        loadState,
        handleInvite,
    } from './services';
    import { onMount } from 'svelte';
    import { scale } from 'svelte/transition';
    import { ModalCreate } from '../modals/modalHandler';

    const core = new Login();
    const modalCreate = new ModalCreate();
    let showManual2FA = false;
    let companyFilter = undefined;
    let sessionExpired = false;

    /* REGISTER AND KYC CONDITIONS PASS */
    let registerQuery = '';

    onMount(async () => {
        if (window) registerQuery = window.location.search;
        await loadState(registerQuery);

        /* LOAD STATES */

        if ($accountInformation.loginStatus === 200) {
            if (registerQuery.indexOf('permission=0') > -1) {
                core.waitingUI();
                userLogoff(false, false);
                modalCreate.modalType = 'Error';
                modalCreate.modalTitle = 'No Permissions To Access Account';
                modalCreate.modalOpen = true;
                modalCreate.create();
                loadState(registerQuery);
                return;
            }
        }

        if (!$LoginInterface.screens.invite && !$LoginInterface.screens.kyc) {
            if (
                $accountInformation.loginStatus === 200 &&
                $accountInformation.kycLevel == 0 &&
                $accountInformation.systemState == 1
            ) {
                // redirect back to dashboard if login state is 200
                core.waitingUI();
                location.replace('/');
            } else if (
                $accountInformation.loginStatus > 0 &&
                $accountInformation.kycLevel == 0 &&
                $accountInformation.systemState == 1
            ) {
                // cases: customer switch
                core.waitingUI();
                core.userLogin();
            } else if ($accountInformation.kycLevel != 0) {
                // reopen KYC form if kyc level not 0
                //core.waitingUI();
                core.userLogin();
            } else if ($accountInformation.systemState == 2) {
                // todo: show error on the login page and login form
                core.waitingUI();
                alert('System Offline');
            } else {
                if ($accountInformation.customerState == 2) {
                    core.waitingUI();
                    alert('Account is locked/hold');
                }
            }
        }

        /* HANDLE SESSION EXPIRED */
        if (registerQuery.indexOf('sessionexpired=') > -1) {
            sessionExpired = true;
            removeURLQuery('sessionexpired');
        }
    });

    const expirationLogin = () => {
        sessionExpired = false;
    };
</script>

<!-- ##################### -->

<main
    class="d-flex justify-content-center i-vc z2 {$device.desktop
        ? 'p-3'
        : $LoginInterface.screens.login
        ? 'p-2'
        : 'p-1'} p-r flex-column {$LoginInterface.screens.register
        ? 'register'
        : $LoginInterface.screens.kyc
        ? 'kyc'
        : 'login'}">
    <div
        class="logo_w z2 maxw100 d-flex flex-column align-items-center justify-content-center {$device.desktop
            ? ''
            : 'p-3'}">
        <img
            class="logo {$device.mobile ? 'my-2' : 'my-4'}"
            src="{src}/ContentTheme/{$themeID}/{$LoginInterface.screens.register ||
            $LoginInterface.screens.kyc
                ? 'logo-white.png'
                : 'logo.png'}"
            alt="Logo" />
    </div>
    {#if $LoginInterface.screens.login || $LoginInterface.screens.invite}
        <div
            class="loginPage_i maxw100 z2 w100 d-flex flex-column align-items-center justify-content-center">
            <!-- INVITE ENTRY -->
            {#if $LoginInterface.screens.invite && $accountInformation.loginStatus == 0}
                <div
                    in:scale={{ duration: 300, start: 0.8, opacity: 1 }}
                    class="_invite d-flex flex-column align-content-center align-items-center w100 shadow-normal">
                    <div class="bg-white w100 b-r p-4 ss">
                        <SvgIcon icon="app/cactus.svg" size={80} className="AlignCenter mb-2" />
                        <span class="db w100 fs120 t-6 text-center mb-2">Invitation</span>
                        <span class="db text-center mb-4"
                            >You have been invited to access a customer account. Accept the
                            invitation by either logging in with your existing account or register a
                            new user account.</span>
                        <hr class="mt-2 dt w100 fl cb" />
                        <div class="row my-3">
                            <div class="col-12 col-md-6">
                                <span class="AlignCenter fs110 t-6 mt-3">Existing Users</span>
                                <span class="AlignCenter fs80 t-4 mb-3 mt-1 text-center"
                                    >You will be able to select a customer account during login.</span>
                                <Button
                                    text={_.GetLabel('login')}
                                    kind="primary"
                                    size="lg"
                                    className="w100 mb-2"
                                    onClick={() => handleInvite('login')} />
                            </div>
                            <div class="col-12 col-md-6">
                                <span class="AlignCenter fs110 t-6 mt-3">New Users</span>
                                <span class="AlignCenter fs80 t-4 mb-3 mt-1 text-center"
                                    >New user will linked to invitation sending customer account.</span>
                                <Button
                                    text={_.GetLabel('register')}
                                    kind="primary"
                                    size="lg"
                                    className="w100 mb-2"
                                    onClick={() => handleInvite('register')} />
                            </div>
                        </div>
                    </div>
                    <Link
                        text={_.GetLabel('cancel')}
                        kind="white"
                        className="loginNote AlignCenter"
                        onClick={() => forceuserLogoff()} />
                </div>
            {/if}

            <!-- LOGIN FORM -->
            {#if $LoginInterface.states.login && !$LoginInterface.objects.loginObj && !$LoginInterface.states.reset}
                <div
                    class="_login d-flex flex-column align-content-center align-items-center w100 shadow-normal">
                    <!-- SESSION EXPIRED MESSAGE -->
                    {#if sessionExpired}
                        <div class="bg-white w100 b-r p-4 mb-3 ss">
                            <SvgIcon icon="app/cactus.svg" size={80} className="AlignCenter mb-2" />
                            <span class="db w100 fs120 t-6 text-center mb-2">Session expired</span>
                            <span class="db text-center mb-3"
                                >Your session has expired due to inactivity.</span>
                            <Button
                                text={_.GetLabel('login')}
                                validate="_login"
                                kind="primary"
                                size="xl"
                                className="w100"
                                onClick={expirationLogin} />
                        </div>
                    {:else}
                        <!-- NORMAL LOGIN SCREEN -->
                        {#if !$accountInformation.isLoggedIn}
                            <div class="w100">
                                <Input
                                    required="silent"
                                    rejectPattern={Regex.Email()}
                                    placeholder="Username"
                                    componentClass="bbl0 bbr0"
                                    bind:value={core.user}
                                    size="xl"
                                    autoFocus />
                                <Input
                                    required="silent"
                                    type="password"
                                    placeholder="Password"
                                    componentClass="btl0 btr0"
                                    bind:value={core.pass}
                                    size="xl"
                                    onKeyUp={(e) => {
                                        e.key == 'Enter' ? () => core.userLogin() : undefined;
                                    }} />
                                <p class="loginNote">
                                    Never share your login credentials with anyone else.
                                </p>
                                <Button
                                    text={_.GetLabel('login')}
                                    validate="_login"
                                    kind="primary"
                                    size="xl"
                                    className="w100"
                                    onClick={() => core.userLogin()} />
                            </div>

                            <Link
                                text="Forgot Password?"
                                className="loginNote"
                                kind="white"
                                onClick={() => {
                                    loginState('reset');
                                }} />
                            <!-- <Link text="Request KYC" className="loginNote" onClick={()=>switchMode("kyc")} />
							<Link text="Register" className="loginNote" onClick={()=>switchMode("register")} /> -->
                        {:else}
                            <Button
                                text="Logoff"
                                kind="primary"
                                size="lg"
                                className="w100"
                                onClick={() => forceuserLogoff()} />
                            <!-- <Button text="Switch" kind="primary" size="lg" className="w100" onClick={switchUser} /> -->
                        {/if}
                    {/if}
                </div>
            {/if}

            <!-- 2FA -->
            {#if $LoginInterface.objects.loginObj && $LoginInterface.states.enter2fa}
                <div
                    class="_2fa d-flex flex-column align-content-center align-items-center w100 bg-white b-r shadow-normal">
                    <h5 class="db p30 text-center mb-0">Two-Factor Authentication</h5>
                    <hr class="w100 m0 p0" />
                    <div class="w100 p30">
                        <h6 class="AlignCenter">Enter Your Token</h6>
                        <p class="db fs90 text-center">
                            Enter the six-digit token that the app generated for you.
                        </p>
                        <div class="_2faTokenB AlignCenter dt">
                            <div class="d-flex justify-content-center mb-3 align-items-stretch">
                                <Input
                                    type="number"
                                    selectAll
                                    autocomplete="off"
                                    placeholder="Your Token"
                                    size="xl"
                                    componentClass="btr0 bbr0 text-center"
                                    bind:value={core.user2FACode}
                                    autoFocus
                                    className="w50"
                                    onKeyUp={(e) => {
                                        e.key == 'Enter' ? () => core.submit2FA() : undefined;
                                    }} />
                                <Button
                                    text="Login"
                                    size="xl"
                                    className="btl0 bbl0"
                                    onClick={() => core.submit2FA()} />
                            </div>
                            <div class="d-flex align-items-center justify-content-center mmt-2">
                                <Checkbox
                                    text="Remember this device"
                                    className="mmt-2"
                                    bind:checked={core.rememberDevice} />
                            </div>
                        </div>
                    </div>
                </div>
                <Link
                    text="Cancel"
                    className="loginNote AlignCenter mt-1"
                    kind="white"
                    onClick={() => forceuserLogoff()} />
            {/if}
            {#if $LoginInterface.objects.loginObj && $LoginInterface.states.create2fa}
                <div
                    class="_2faCreate d-flex flex-column align-content-center align-items-center w100 bg-white b-r shadow-normal">
                    <div class="w100 p30 text-center">
                        <h5 class="db text-center mb-3">Two-Factor Authentication</h5>
                        <p class="fs90 mb-0 text-center maxw70 AlignCenter mmaxw100">
                            Your accounts needs a 2FA protection in order to login. Please scan the
                            QR code generated, or enter key manually into your Google Authenticator
                            application.
                        </p>
                    </div>
                    <hr class="w100 m0 p0" />
                    <div class="w100 p30">
                        <div class="row g-3">
                            <div class="col-12 col-md-4 text-center">
                                <Label text="Step 1" className="mb-1" />
                                <h6 class="db w100 mb-3">Get the Authenticator App</h6>

                                <img
                                    class="w75 mb-4"
                                    src="/ui/public/content/images/google-auth.png"
                                    alt="Google Authenticator Logo" />

                                <div class="dt wa AlignCenter">
                                    <Link
                                        className="fl cl me-1"
                                        href="https://apps.apple.com/us/app/google-authenticator/id388497605"
                                        target="_new">
                                        <img
                                            width="80"
                                            src="/ui/public/content/images/apple-store.svg"
                                            alt="Google Authenticator App - Apple Store" />
                                    </Link>
                                    <Link
                                        className="fl cr"
                                        href="https://play.google.com/store/apps/details?id=com.google.android.apps.authenticator2&hl=sl&gl=US"
                                        target="_new">
                                        <img
                                            width="90"
                                            src="/ui/public/content/images/googe-play.svg"
                                            alt="Google Authenticator App - Google Play" />
                                    </Link>
                                </div>
                            </div>
                            <div class="col-12 col-md-4 text-center">
                                <Label text="Step 2" className="mb-1" />
                                <h6 class="db w100">Scan this QR code</h6>
                                <img
                                    class="w80 AlignCenter"
                                    src={$LoginInterface.objects.loginObj.data.url}
                                    alt="Authenticator QR Code" />
                                <Link
                                    text="Can't scan?"
                                    className="AlignCenter dib"
                                    onClick={() => (showManual2FA = true)} />
                                {#if showManual2FA}
                                    <span class="fs100 mt-1 mb-2 db t-6"
                                        >Enter the code manually</span>
                                    <div class="d-flex gap-2">
                                        <Input
                                            value={$LoginInterface.objects.loginObj.data.entryKey}
                                            componentClass="round text-center t-6"
                                            selectAll
                                            readOnly />
                                        <Button
                                            icon="clipboard"
                                            size="sm"
                                            kind="default"
                                            clipboard={$LoginInterface.objects.loginObj.data
                                                .entryKey} />
                                    </div>
                                {/if}
                            </div>
                            <div class="_2faEnterNew col-12 col-md-4 text-center">
                                <Label text="Step 3" className="mb-1" />
                                <h6 class="db w100">Set up Authenticator</h6>
                                <p class="mb-4 db">
                                    Enter the six-digit token that the app generated for you.
                                </p>
                                <Input
                                    size="xl"
                                    required
                                    componentClass="text-center"
                                    className="mb-2"
                                    placeholder="Token"
                                    bind:value={core.user2FACode}
                                    onKeyUp={(e) => {
                                        e.key == 'Enter' ? () => core.submit2FA() : undefined;
                                    }} />
                                <Button
                                    text="Confirm"
                                    size="xl"
                                    className="w100"
                                    validate="_2faEnterNew"
                                    onClick={() => core.submit2FA()} />
                            </div>
                        </div>
                    </div>
                </div>
            {/if}

            <!-- SELECT COMPANY -->
            {#if $LoginInterface.objects.loginObj && $LoginInterface.objects.companyList && $LoginInterface.states.customers}
                <div
                    in:scale={{ duration: 300, start: 0.8, opacity: 1 }}
                    class="_company d-flex flex-column align-content-center align-items-center w100 bg-blur b-r shadow-normal">
                    <div
                        class="c_head w100 p20 bg-blur d-flex flex-column align-items-center justify-content-center b-r-t-l b-r-t-r ss z10">
                        <h6 class="mb0">Choose a Customer</h6>
                        <div class="d-flex gap-2 mt-3 w100">
                            {#if $LoginInterface.objects.companyList.groups.length > 0}
                                <Dropdown
                                    placeholder="Filter by Group"
                                    className="flex-1"
                                    forceDefault={[{ text: 'All', value: '' }]}
                                    items={$LoginInterface.objects.companyList.groups}
                                    bind:selectedValue={companyFilter} />
                            {/if}
                            <Search
                                element="companyList"
                                size="lg"
                                className="w100"
                                child="company_btn" />
                        </div>
                    </div>
                    <div id="companyList" class="companyList w100 p20 shadow-normal">
                        {#if $LoginInterface.objects.companyList['pinned'].length > 0}
                            <ul>
                                {#each $LoginInterface.objects.companyList['pinned'] as company, i}
                                    {#if !companyFilter || (companyFilter && companyFilter == company['tag'])}
                                        <li>
                                            <div
                                                class="br mb-2 p-r company_btn"
                                                on:click|preventDefault={() =>
                                                    core.selectCustomer(company['id'])}>
                                                <div
                                                    class="w100 db company_btn_i d-flex flex-column justify-content-center align-items-center">
                                                    <Link
                                                        icon="pin-unset"
                                                        className="text-muted p-a l0 l-l c_pin active"
                                                        iconSize="xs"
                                                        onClick={() =>
                                                            core.companyPin(
                                                                false,
                                                                i,
                                                                company['id']
                                                            )} />
                                                    <span class="tag db t-6 fs80 text-muted w100"
                                                        >{company['tag']}</span>
                                                    <span class="name db t-6 w100 text-muted"
                                                        >{company['name']}</span>
                                                </div>
                                            </div>
                                        </li>
                                    {/if}
                                {/each}
                            </ul>
                        {/if}
                        {#if $LoginInterface.objects.companyList['pinned'].length > 0 && $LoginInterface.objects.companyList['notpinned'].length > 0}
                            <br />
                        {/if}
                        {#if $LoginInterface.objects.companyList['notpinned'].length > 0}
                            <ul>
                                {#each $LoginInterface.objects.companyList['notpinned'] as company, i}
                                    {#if !companyFilter || (companyFilter && companyFilter == company['tag'])}
                                        <li>
                                            <div
                                                class="br mb-2 p-r company_btn"
                                                on:click|preventDefault={() =>
                                                    core.selectCustomer(company['id'])}>
                                                <div
                                                    class="w100 db company_btn_i d-flex flex-column justify-content-center align-items-center">
                                                    <Link
                                                        icon="pin-set"
                                                        className="text-muted p-a l0 l-l c_pin"
                                                        iconSize="sm"
                                                        onClick={() =>
                                                            core.companyPin(
                                                                true,
                                                                i,
                                                                company['id']
                                                            )} />
                                                    <span class="tag db t-6 fs80 text-muted w100"
                                                        >{company['tag']}</span>
                                                    <span class="name db t-6 w100 text-muted"
                                                        >{company['name']}</span>
                                                </div>
                                            </div>
                                        </li>
                                    {/if}
                                {/each}
                            </ul>
                        {/if}
                    </div>
                    <div class="w100 p20">
                        <Button
                            text="Logoff"
                            kind="default"
                            className="btn-w1 AlignCenter"
                            onClick={() => forceuserLogoff()} />
                    </div>
                </div>
            {/if}

            <!-- SECURITY QUESTIONS -->
            {#if $LoginInterface.objects.loginObj && $LoginInterface.states.questions}
                <div
                    class="_secQ d-flex flex-column align-content-center align-items-center w100 bg-white b-r shadow-normal">
                    <div class="w100 p30 text-center">
                        <h5 class="db text-center mb-2">Set Security Questions</h5>
                        <p class="fs90 mb-0">
                            Providing security questions and answers is required. You will need to
                            enter them for high-risk system operations, like exporting wallet keys.
                        </p>
                    </div>
                    <hr class="w100 m0 p0" />
                    <div class="w100 p30">
                        <Dropdown
                            required
                            label="Security Question 1"
                            placeholder="Security Question 1"
                            className="mb-2"
                            items={$LoginInterface.objects.loginObj['data'][1]}
                            itemsConstructor="text:Value,value:ID"
                            bind:selectedValue={core.q1} />
                        <Input
                            required
                            label="Security Answer 1"
                            placeholder="Answer 1"
                            className="mb-4"
                            bind:value={core.a1} />

                        <Dropdown
                            required
                            label="Security Question 2"
                            placeholder="Security Question 2"
                            className="mb-2"
                            items={$LoginInterface.objects.loginObj['data'][2]}
                            itemsConstructor="text:Value,value:ID"
                            bind:selectedValue={core.q2} />
                        <Input
                            required
                            label="Security Answer 2"
                            placeholder="Answer 2"
                            className="mb-4"
                            bind:value={core.a2} />

                        <Dropdown
                            required
                            label="Security Question 3"
                            placeholder="Security Question 3"
                            className="mb-2"
                            items={$LoginInterface.objects.loginObj['data'][3]}
                            itemsConstructor="text:Value,value:ID"
                            bind:selectedValue={core.q3} />
                        <Input
                            required
                            label="Security Answer 3"
                            placeholder="Answer 3"
                            className="mb-4"
                            bind:value={core.a3} />

                        <Button
                            text="Continue"
                            size="lg"
                            className="w100"
                            validate="_secQ"
                            onClick={() => core.submitSecQ()} />
                    </div>
                </div>
            {/if}

            <!-- RESET PASSWORD -->
            {#if $LoginInterface.states.reset}
                <div
                    class="_resetPass d-flex flex-column align-content-center align-items-center w100 bg-white b-r shadow-normal">
                    <div class="w100 p30 text-center">
                        <h5 class="db text-center mb-2">{_.GetLabel('Recover Your Password')}</h5>
                        <p class="fs90 mb-0">{_.GetHelp('recoverPass')}</p>
                    </div>
                    <hr class="w100 m0 p0" />
                    <div class="w100 p30">
                        <Input
                            required
                            label="Email Address"
                            type="email"
                            size="xl"
                            placeholder="Your Email Address"
                            className="mb-4"
                            bind:value={core.resetPassEmail}
                            onKeyUp={(e) => {
                                e.key == 'Enter' ? () => core.requestPassResetCode() : undefined;
                            }} />
                        <Button
                            text="Recover"
                            size="lg"
                            className="w100"
                            validate="_resetPass"
                            onClick={() => core.requestPassResetCode()} />
                    </div>
                </div>
                <Link
                    text="Cancel"
                    className="loginNote AlignCenter mt-1"
                    kind="white"
                    onClick={() => loginState('login')} />
            {/if}
            {#if $LoginInterface.states.recover}
                <div
                    class="_resetPass d-flex flex-column align-content-center align-items-center w100 bg-white b-r shadow-normal">
                    <div class="w100 p30 text-center">
                        <h5 class="db text-center mb-2">Set a New Password</h5>
                    </div>
                    <hr class="w100 m0 p0" />
                    <div class="w100 p30">
                        <Input
                            required
                            label="New Password"
                            type="password"
                            size="xl"
                            className="mb-4"
                            bind:value={core.pass} />
                        <Input
                            required
                            label="Confirm Password"
                            type="password"
                            size="xl"
                            className="mb-4"
                            onKeyUp={(e) => {
                                e.key == 'Enter' ? core.submitNewPassword() : undefined;
                            }} />
                        <Button
                            text="Recover"
                            size="lg"
                            className="w100"
                            validate="_resetPass"
                            onClick={() => core.submitNewPassword()} />
                    </div>
                </div>
                <Link
                    text="Cancel"
                    className="loginNote AlignCenter mt-1"
                    kind="white"
                    onClick={() => loginState('login')} />
            {/if}
        </div>
    {/if}
    {#if $LoginInterface.screens.register || $LoginInterface.screens.kyc}
        <div class="_fullpage maxw100 align-items-center justify-content-center b-r d-flex z2">
            <div
                class="_fullpage_r maxw100 b-r shadow-menu bg-white {$device.desktop
                    ? 'p-5'
                    : 'p-4'} d-flex flex-1 flex-column align-items-center justify-content-center">
                {#if $LoginInterface.screens.register}
                    <Register
                        query={registerQuery}
                        on:reject={() => forceuserLogoff()}
                        on:success={() => {
                            loginState('login');
                            loginScreen('login');
                        }} />
                {/if}
                {#if $LoginInterface.screens.kyc}
                    <KYC
                        data={$LoginInterface.objects.loginObj}
                        on:logout={() => forceuserLogoff()}
                        on:complete={() => loginState('kyc_complete')} />
                {/if}
                {#if !$LoginInterface.states.kyc_complete}
                    <Button
                        text={$LoginInterface.screens.kyc ? 'Skip KYC' : 'Cancel'}
                        kind="default round btn-w1"
                        className="mt-2"
                        onClick={() => window.location.replace('/login')} />
                {/if}
            </div>
        </div>
    {/if}
    <div class="altBg_w">
        <div
            id="altStyleBG"
            class="altStyle_bg z1"
            style="background-image:url('{src}/ContentTheme/{$themeID}/altStyle-1.jpg');" />
    </div>
</main>

<style>
    main {
        width: 100vw;
        overflow: hidden;
        min-height: 100vh;
    }

    .loginPage_i {
        width: 100%;
    }

    .logo_w {
        width: 100%;
    }

    .altBg_w {
        max-height: 100%;
        height: 100%;
        width: 100%;
        z-index: 1;
        position: absolute;
        overflow: hidden !important;
    }

    .altStyle_bg {
        background: none;
        display: block;
        position: fixed;
        width: 100%;
        height: 100%;
        z-index: 0;
        top: 0;
        left: 0;
        right: 0;
        bottom: 0;
        background-size: cover;
        background-repeat: no-repeat;
        background-position: center center;
        animation: breath 115s linear infinite;
        -webkit-animation: breath 115s linear infinite;
    }

    .altStyle_bg::before {
        content: '';
        opacity: 0;
        transition: all 1.4s ease;
    }

    main.kyc .altStyle_bg,
    main.register .altStyle_bg {
        transition: all 0.3s ease;
        width: 100%;
        max-height: 100vh;
    }

    main.kyc .altStyle_bg:before,
    main.register .altStyle_bg:before {
        content: '';
        display: block;
        width: 100%;
        height: 100%;
        position: absolute;
        top: 0;
        left: 0;
        z-index: 5;
        opacity: 0.75;
    }
    :global(.loginNote) {
        display: block;
        color: white !important;
        text-align: center;
        padding: 10px 0;
        margin: 0;
        font-size: 13px;
        font-weight: 600;
        text-shadow: 1px 2px 5px rgb(0 0 0 / 60%);
    }

    ._login {
        max-width: 400px;
    }
    ._invite {
        max-width: 600px;
    }
    :global(._login .bbInput input.error) {
        outline: none !important;
        background-color: #fff0f0 !important;
    }

    ._company {
        max-width: 500px;
    }
    .companyList {
        max-height: 400px;
        overflow-x: hidden;
        overflow-y: auto;
    }
    .companyList ul {
        list-style: none;
        padding: 0;
        margin: 0;
    }
    .companyList ul li > div {
        background: #ffffff94;
        border-radius: 5px;
        box-shadow: 0 5px 13px -10px rgb(23 50 109 / 19%);
        cursor: pointer;
        display: block;
        margin: 0;
        padding: 6px 12px;
        text-align: center;
        width: 100%;
    }
    .companyList ul li > div:hover {
        background: #fff;
    }
    .company_btn_i {
        height: 34px;
    }
    :global(.c_pin) {
        margin-left: 15px;
        opacity: 0;
    }
    :global(.companyList ul li > div:hover .c_pin, .c_pin.active) {
        opacity: 0.3;
    }
    :global(.c_pin:hover) {
        opacity: 1 !important;
    }

    ._2fa {
        max-width: 500px;
    }
    ._2faCreate {
        max-width: 860px;
    }
    ._2faTokenB {
        max-width: 310px;
    }
    :global(._2faTokenB button) {
        min-width: 100px;
    }

    ._secQ {
        max-width: 500px;
    }

    ._resetPass {
        max-width: 500px;
    }

    ._fullpage {
        width: 800px;
    }

    /* desktop only */
    @media only screen and (min-width: 992px) {
        .logo {
            max-width: 200px;
            max-height: 35px;
        }
    }

    /* mobile only and tablet */
    @media only screen and (max-width: 991px) {
        .logo {
            max-width: 140px;
            max-height: 35px;
        }
        ._fullpage {
            width: 100%;
        }
    }
</style>
