const card = document.getElementById("card");
const title = document.getElementById("title");
const desc = document.querySelector(".description");
const input = document.querySelector("#nameInput");
const btn = document.querySelector("#btn");

// 1. Content changes
title.textContent = "Welcome to DOM Practice";
desc.innerHTML = "Learning <strong>DOM manipulation</strong> step by step.";

// 2. Style changes (inline CSS via JS)
card.style.border = "2px solid #333";
card.style.padding = "20px";
card.style.borderRadius = "10px";
card.style.backgroundColor = "#f4f6f8";
card.style.maxWidth = "320px";

title.style.color = "#1a73e8";
btn.style.backgroundColor = "#1a73e8";
btn.style.color = "white";
btn.style.border = "none";
btn.style.padding = "8px 14px";
btn.style.borderRadius = "5px";
btn.style.cursor = "pointer";

// 3. Events
// Fires when the user finishes typing and clicks outside the input (or presses Enter)
input.addEventListener("change", function (event) {
  const name = input.value.trim();

  if (name === "") {
    desc.textContent = "Input was cleared.";
    return;
  }

  desc.textContent = `Draft name ready: ${name} (click button to update)`;
  desc.style.color = "#555";
});

btn.addEventListener("click", function(event) {
    const name = input.value.trim()

    if(name === "") {
        title.textContent = "Please enter a name"
        title.style.color = "red"
        return
    }

    title.textContent = `Welcome, ${name}!`;
    title.style.color = "#188038";
    desc.innerHTML = `Card updated for <strong>${name}</strong>.`;
    input.value = "";

    console.log("Type:", event.type);
    console.log("Target:", event.target);
    console.log("Mouse X, Y:", event.clientX, event.clientY);
})

// Event Bubbling 

// Parent listener on the card
card.addEventListener("click", function (event) {
  console.log("CARD clicked!");
  console.log("  target (what you clicked):", event.target.id);
  console.log("  currentTarget (whose listener ran):", event.currentTarget.id);
});

// Child listener on the button
btn.addEventListener("click", function (event) {
  console.log("BUTTON clicked!");
  console.log("  target:", event.target.id);
  console.log("  currentTarget:", event.currentTarget.id);

  // event.stopPropagation();
});