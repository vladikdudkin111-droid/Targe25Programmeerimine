//tuleb teha funktsioonid, mis kutsuvad vaates esile muutused
//nimedeks ReceiveMessage ja see on seotud elementId messageList
//j'rgmine on seotud elementId-ga sendButton

//sendButtoni all on elementId-d userInput, messageInput ja sendMessage

"use strict";

    // Loome ühenduse SignalR serveriga
    var connection = new signalR.HubConnectionBuilder()
        .withUrl("/chatHub")
        .build();

    // Keelame saatmisnupu enne ühenduse loomist
    document.getElementById("sendButton").disabled = true;

    // Võtame vastu sõnumid ja kuvame need nimekirjas
    connection.on("ReceiveMessage", function(user, message) {
        var li = document.createElement("li");

        document.getElementById("messagesList").appendChild(li);

        li.textContent = `${user} says: ${message}`;
    });

    // Käivitame ühenduse ja aktiveerime saatmisnupu
    connection.start().then(function() {
        document.getElementById("sendButton").disabled = false;
    }).catch(function(err) {
        return console.error(err.toString());
    });

    // Saadame sõnumi nupule vajutamisel
    document.getElementById("sendButton")
        .addEventListener("click", function(event) {

            var user = document.getElementById("userInput").value;
            var message = document.getElementById("messageInput").value;

            connection.invoke("SendMessage", user, message)
                .catch(function(err) {
                    return console.error(err.toString());
                });

            event.preventDefault();
        });