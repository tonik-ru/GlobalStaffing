# create mobile localhost link for testing on real device

1. VS CODE activate a PORT to 5555 which will generate something like https://xxxxx-5555.euw.devtunnels.ms/
2. make sure https://xxxxx-5555.euw.devtunnels.ms is in domains.json
3. make sure to add https://www.globaltest.com to your IIS and point it to Build folder
4. using NGROK make a tunnel to https://www.globaltest.com by running ngrok http --domain=bbadev.ngrok.app https://www.globaltest.com
5. domains.json should have this setup:

{
"id": 2,
"domain": "https://hphxqzqk-5555.euw.devtunnels.ms",
"name": "DEV EZB",
"api": "https://bbadev.ngrok.app",
"cf": "local",
"meta_content": "Demo meta content text..."
},

6. make sure to add SSL exception for https://www.globaltest.com
7. run https://xxxxx-5555.euw.devtunnels.ms
