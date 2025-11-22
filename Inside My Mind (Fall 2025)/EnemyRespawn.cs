using UnityEngine;

public class EnemyRespawn : MonoBehaviour {

    [SerializeField] GameObject enemy;
    bool enemyGone;
    [SerializeField] float respawnTime;
    float respawnTimer;

    void Start() {
        enemyGone = false;
    }

    // Update is called once per frame
    void Update() {
        if(enemyGone) {
            respawnTimer -= Time.deltaTime;
            if(respawnTimer <= 0) {
                Instantiate(enemy, transform.position, transform.rotation);
                enemyGone = false;
            }
        }
    }

    private void OnTriggerExit2D(Collider2D collision) {
        if(collision.CompareTag("Enemy")) {
            respawnTimer = respawnTime;
            enemyGone = true;
        }
    }
}
