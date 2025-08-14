# create mobile localhost link for testing on real device

1. VS CODE activate a PORT to 5555 which will generate something like https://xxxxx-5555.euw.devtunnels.ms/
2. make sure https://xxxxx-5555.euw.devtunnels.ms is in domains.json
3. make sure to add https://www.globaltest.com to your IIS and point it to Build folder
4. run Conveyor to obtain IP to globaltest.com like https://192.168.185.14:45455
5. link NGROK by running ngrok http --domain=instantly-golden-pangolin.ngrok-free.app https://192.168.185.14:45455
6. domains.json should have this setup:

{
"id": 2,
"domain": "https://xxxxx-5555.euw.devtunnels.ms",
"name": "DEV EZB",
"api": "instantly-golden-pangolin.ngrok-free.app",
"cf": "local",
"meta_content": "Demo meta content text..."
},

7. make sure to add SSL exception for https://www.globaltest.com
8. run https://xxxxx-5555.euw.devtunnels.ms
